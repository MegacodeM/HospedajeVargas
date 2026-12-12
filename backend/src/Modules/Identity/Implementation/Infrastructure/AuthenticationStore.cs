using Hv.Identity.Application;
using Hv.Identity.Contracts;
using Hv.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Hv.Identity.Infrastructure;

public sealed class AuthenticationStore(IdentityDbContext db) : IAuthenticationStore
{
    private sealed class LocalTransaction(IDbContextTransaction transaction) : IIdentityLocalTransaction
    {
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);
        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
    public async Task<IIdentityLocalTransaction> BeginAsync(CancellationToken ct) => new LocalTransaction(await db.Database.BeginTransactionAsync(ct));
    public Task<HvUser?> LockUserReadOnlyAsync(Guid id, CancellationToken ct) => db.Users.FromSqlInterpolated($"SELECT * FROM identity.users WHERE id={id} FOR UPDATE").AsNoTracking().SingleOrDefaultAsync(ct);
    public Task<UserSession?> LockSessionReadOnlyAsync(Guid id, CancellationToken ct) => db.Sessions.FromSqlInterpolated($"SELECT * FROM identity.sessions WHERE id={id} FOR UPDATE").AsNoTracking().SingleOrDefaultAsync(ct);
    public async Task TouchSessionAsync(Guid id, DateTimeOffset now, CancellationToken ct) => await db.Sessions.Where(x => x.Id == id).ExecuteUpdateAsync(update => update.SetProperty(x => x.LastSeenAt, now), ct);
    public Task OpenAsync(CancellationToken ct) => db.Database.OpenConnectionAsync(ct);
    public async Task<LoginThrottle> LockThrottleAsync(byte[] key, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO identity.login_throttles(account_key,window_start,failures) VALUES ({key},clock_timestamp(),0) ON CONFLICT (account_key) DO NOTHING", ct);
        return await db.LoginThrottles.FromSqlInterpolated($"SELECT * FROM identity.login_throttles WHERE account_key={key} FOR UPDATE").SingleAsync(ct);
    }
    public Task<HvUser?> LockByEmailAsync(string email, CancellationToken ct) => db.Users.FromSqlInterpolated($"SELECT * FROM identity.users WHERE normalized_email={email} FOR UPDATE").SingleOrDefaultAsync(ct);
    public Task<HvUser?> LockUserAsync(Guid id, CancellationToken ct) => db.Users.FromSqlInterpolated($"SELECT * FROM identity.users WHERE id={id} FOR UPDATE").SingleOrDefaultAsync(ct);
    public Task<UserSession?> LockSessionAsync(Guid id, CancellationToken ct) => db.Sessions.FromSqlInterpolated($"SELECT * FROM identity.sessions WHERE id={id} FOR UPDATE").SingleOrDefaultAsync(ct);
    public Task<string?> GetRoleAsync(Guid id, CancellationToken ct) => (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ur.UserId == id select r.Name).SingleOrDefaultAsync(ct);
    public Task<DirectoryUser?> GetUserAsync(Guid id, CancellationToken ct) => (from u in db.Users.AsNoTracking() join ur in db.UserRoles on u.Id equals ur.UserId join r in db.Roles on ur.RoleId equals r.Id where u.Id == id && u.Active select new DirectoryUser(u.Id, u.Name, u.Email!, r.Name!, u.Active, u.Version)).SingleOrDefaultAsync(ct);
    public async Task<DateTimeOffset> NowAsync(CancellationToken ct)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = db.Database.CurrentTransaction!.GetDbTransaction(); command.CommandText = "SELECT clock_timestamp()";
        return new DateTimeOffset(DateTime.SpecifyKind((DateTime)(await command.ExecuteScalarAsync(ct))!, DateTimeKind.Utc));
    }
    public void AddUser(HvUser user, Guid role) { db.Users.Add(user); db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = role }); }
    public void AddSession(UserSession session) => db.Sessions.Add(session);
    public async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: "23505" }) { throw new DuplicateAccountException(e); }
    }
    public void Clear() => db.ChangeTracker.Clear();
    public bool InTransaction => db.Database.CurrentTransaction is not null;
    public async Task LockAdminGuardAsync(CancellationToken ct) => await db.Database.ExecuteSqlRawAsync("SELECT id FROM identity.admin_guard WHERE id=1 FOR UPDATE", ct);
    public Task<int> CountActiveAdminsAsync(CancellationToken ct) => (from u in db.Users join ur in db.UserRoles on u.Id equals ur.UserId join r in db.Roles on ur.RoleId equals r.Id where u.Active && r.Name == "ADMIN" select u.Id).CountAsync(ct);
    public Task<Guid> GetRoleIdAsync(string role, CancellationToken ct) => db.Roles.Where(r => r.Name == role).Select(r => r.Id).SingleAsync(ct);
    public async Task SetRoleAsync(Guid userId, string role, CancellationToken ct)
    {
        var link = await db.UserRoles.SingleAsync(x => x.UserId == userId, ct);
        db.UserRoles.Remove(link);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = userId, RoleId = await GetRoleIdAsync(role, ct) });
    }
    public async Task RevokeSessionsAsync(Guid id, CancellationToken ct) => await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE identity.sessions SET revoked_at=clock_timestamp() WHERE user_id={id} AND revoked_at IS NULL", ct);
    public Task<IdentityAccount?> GetAccountAsync(Guid id, CancellationToken ct) => (from u in db.Users.AsNoTracking() join ur in db.UserRoles on u.Id equals ur.UserId join r in db.Roles on ur.RoleId equals r.Id where u.Id == id && u.Active select new IdentityAccount(u.Id, u.Name, r.Name!, u.RoleVersion)).SingleOrDefaultAsync(ct);
    public async Task<bool> AnyAdminAsync(CancellationToken ct) { var id = await GetRoleIdAsync("ADMIN", ct); return await db.UserRoles.AnyAsync(link => link.RoleId == id, ct); }
    public async Task<UserDirectoryPage> ListAsync(int page, int pageSize, string? role, bool? active, CancellationToken ct)
    {
        var query = from u in db.Users.AsNoTracking() join ur in db.UserRoles on u.Id equals ur.UserId join r in db.Roles on ur.RoleId equals r.Id
                    where (role == null || r.Name == role) && (active == null || u.Active == active)
                    select new { u.Id, u.Name, u.Email, Role = r.Name, u.Active, u.Version };
        var total = await query.CountAsync(ct); var skip = ((long)page - 1) * pageSize;
        var rows = skip > int.MaxValue ? [] : await query.OrderBy(u => u.Id).Skip((int)skip).Take(pageSize).ToListAsync(ct);
        return new(rows.Select(u => new DirectoryUser(u.Id, u.Name, u.Email!, u.Role!, u.Active, u.Version)).ToList(), page, pageSize, total);
    }
    public async Task<HousekeepingCandidatePage> ListHousekeepingCandidatesAsync(int page,int pageSize,CancellationToken ct)
    {
        var query=from u in db.Users.AsNoTracking() join ur in db.UserRoles on u.Id equals ur.UserId join r in db.Roles on ur.RoleId equals r.Id
                  where u.Active && r.Name=="HOUSEKEEPING" select new {u.Id,u.Name};
        var total=await query.CountAsync(ct);var skip=((long)page-1)*pageSize;
        var rows=skip>int.MaxValue?[]:await query.OrderBy(x=>x.Name.ToUpper()).ThenBy(x=>x.Id).Skip((int)skip).Take(pageSize).ToListAsync(ct);
        return new(rows.Select(x=>new HousekeepingCandidate(x.Id,x.Name)).ToList(),page,pageSize,total);
    }
    public async Task<IReadOnlyList<Guid>> GetOperationalStaffIdsAsync(CancellationToken ct)=>
        await (from u in db.Users.AsNoTracking() join ur in db.UserRoles on u.Id equals ur.UserId join r in db.Roles on ur.RoleId equals r.Id
               where u.Active && (r.Name=="ADMIN" || r.Name=="RECEPTIONIST") orderby u.Id select u.Id).ToListAsync(ct);
}
