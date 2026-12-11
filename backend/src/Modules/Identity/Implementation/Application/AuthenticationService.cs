using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Hv.Identity.Contracts;
using Hv.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace Hv.Identity.Application;

public sealed class AuthenticationService(IAuthenticationStore store, IAuthenticationTransaction transaction, IAuthenticationAudit audit, IPasswordHasher<HvUser> hasher, IConfiguration config)
{
    private static readonly HvUser DummyUser = new();
    private static readonly PasswordHasher<HvUser> DummyHasher = new();
    private static readonly string DummyHash = DummyHasher.HashPassword(DummyUser, Guid.NewGuid().ToString("N"));
    private static readonly Guid CustomerRole = Guid.Parse("00000000-0000-4000-8000-000000000004");
    private static bool ValidEmail(string? email) => email is { Length: > 0 and <= 254 } && new EmailAddressAttribute().IsValid(email);
    private static DirectoryUser View(HvUser u, string role) => new(u.Id, u.Name, u.Email!, role, u.Active, u.Version);
    private static AuthenticationAuditFacts Facts(Guid? id, AuthenticationAuditRole role, AuthenticationAuditAction action, Guid? resource, Guid correlation) => new(id, role, action, resource, correlation);
    private Task<bool> Reject(Guid correlation, CancellationToken ct) => audit.AppendRejectionAsync(Facts(null, AuthenticationAuditRole.ANONYMOUS, AuthenticationAuditAction.VALIDATION_REJECTED, null, correlation), ct);

    public async Task<AuthenticationResult> RegisterAsync(RegisterCustomer input, Guid correlation, CancellationToken ct)
    {
        var name = input.Name?.Trim(); var email = input.Email?.Trim();
        if (name is not { Length: > 0 and <= 120 } || !ValidEmail(email) || !PasswordLengthValidator.IsValidLength(input.Password))
        { await Reject(correlation, ct); return new(400); }
        var normalized = email!.Normalize().ToUpperInvariant();
        var user = new HvUser { Id = Guid.NewGuid(), Name = name, Email = email, UserName = email, NormalizedEmail = normalized, NormalizedUserName = normalized, SecurityStamp = Guid.NewGuid().ToString(), ConcurrencyStamp = Guid.NewGuid().ToString(), CreatedAt = DateTimeOffset.UtcNow };
        user.PasswordHash = hasher.HashPassword(user, input.Password!);
        try
        {
            await store.OpenAsync(ct);
            await transaction.ExecuteAsync(async token =>
            {
                store.AddUser(user, CustomerRole);
                await store.SaveAsync(token);
                await audit.AppendSuccessAsync(Facts(user.Id, AuthenticationAuditRole.CUSTOMER, AuthenticationAuditAction.RESOURCE_CHANGED, user.Id, correlation), token);
            }, ct);
        }
        catch (DuplicateAccountException)
        {
            store.Clear(); await Reject(correlation, ct); return new(409, ProblemCode: "DUPLICATE_RESOURCE");
        }
        return new(201, View(user, "CUSTOMER"));
    }

    public async Task<AuthenticationResult> LoginAsync(LoginRequest input, string origin, Guid correlation, CancellationToken ct)
    {
        var email = input.Email?.Trim();
        if (!ValidEmail(email) || input.Password is not { Length: > 0 and <= 128 })
        { await Reject(correlation, ct); return new(401, ProblemCode: "INVALID_CREDENTIALS"); }
        byte[] key;
        try { key = Convert.FromBase64String(config["Identity:ThrottleKey"] ?? ""); }
        catch (FormatException) { return new(503); }
        if (key.Length < 32) { CryptographicOperations.ZeroMemory(key); return new(503); }
        var normalized = email!.Normalize().ToUpperInvariant();
        var accountKey = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes("account:" + normalized));
        var ipKey = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes("ip:" + origin));
        CryptographicOperations.ZeroMemory(key);
        HvUser? loggedIn = null; string? role = null; var sessionId = Guid.Empty; var status = 401; var retryAfter = 60;
        await store.OpenAsync(ct);
        await transaction.ExecuteAsync(async token =>
        {
            var ip = await store.LockThrottleAsync(ipKey, token);
            var account = await store.LockThrottleAsync(accountKey, token);
            var now = await store.NowAsync(token);
            if (ip.WindowStart.AddMinutes(1) <= now) { ip.WindowStart = now; ip.Failures = 0; }
            if (account.BlockedUntil <= now) account.BlockedUntil = null;
            if (account.WindowStart.AddMinutes(15) <= now && account.BlockedUntil is null) { account.WindowStart = now; account.Failures = 0; }
            ip.Failures++;
            if (ip.Failures > 20 || account.BlockedUntil > now)
            {
                status = 429;
                var until = account.BlockedUntil > now ? account.BlockedUntil.Value : ip.WindowStart.AddMinutes(1);
                retryAfter = Math.Max(1, (int)Math.Ceiling((until - now).TotalSeconds));
            }
            else
            {
                var user = await store.LockByEmailAsync(normalized, token);
                var verified = user is null ? DummyHasher.VerifyHashedPassword(DummyUser, DummyHash, input.Password) : hasher.VerifyHashedPassword(user, user.PasswordHash!, input.Password);
                if (user is null || !user.Active || verified == PasswordVerificationResult.Failed)
                { account.Failures++; if (account.Failures >= 5) account.BlockedUntil = now.AddMinutes(15); }
                else
                {
                    role = await store.GetRoleAsync(user.Id, token);
                    if (role is "CUSTOMER" or "ADMIN" or "RECEPTIONIST" or "HOUSEKEEPING")
                    {
                        account.Failures = 0; account.BlockedUntil = null; account.WindowStart = now;
                        sessionId = Guid.NewGuid(); store.AddSession(new UserSession { Id = sessionId, UserId = user.Id, CreatedAt = now, LastSeenAt = now, RoleVersion = user.RoleVersion });
                        loggedIn = user; status = 200;
                    }
                }
            }
            await store.SaveAsync(token);
            if (loggedIn is not null) await audit.AppendSuccessAsync(Facts(loggedIn.Id, Enum.Parse<AuthenticationAuditRole>(role!), AuthenticationAuditAction.RESOURCE_CHANGED, loggedIn.Id, correlation), token);
        }, ct);
        if (loggedIn is null)
        {
            await Reject(correlation, ct);
            return status == 429 ? new(status, RetryAfter: retryAfter) : new(status, ProblemCode: "INVALID_CREDENTIALS");
        }
        var path = role switch { "ADMIN" => "/admin", "RECEPTIONIST" => "/receptionist", "HOUSEKEEPING" => "/housekeeping", _ => input.ReturnPath == "/reservar" ? "/reservar" : "/" };
        return new(200, View(loggedIn, role!), sessionId, path);
    }
    public Task<DirectoryUser?> GetUserAsync(Guid id, CancellationToken ct) => store.GetUserAsync(id, ct);
    public async Task<bool> LogoutAsync(Guid id, Guid sessionId, string role, Guid correlation, CancellationToken ct)
    {
        await store.OpenAsync(ct); var revoked = false;
        await transaction.ExecuteAsync(async token =>
        {
            var user = await store.LockUserAsync(id, token);
            var session = await store.LockSessionAsync(sessionId, token);
            var now = await store.NowAsync(token);
            if (user is null || session is null || !user.Active || session.UserId != id || session.RevokedAt is not null || session.RoleVersion != user.RoleVersion || now >= session.LastSeenAt.AddMinutes(30) || now >= session.CreatedAt.AddHours(8)) return;
            session.RevokedAt = now; await store.SaveAsync(token);
            await audit.AppendSuccessAsync(Facts(id, Enum.Parse<AuthenticationAuditRole>(role), AuthenticationAuditAction.RESOURCE_CHANGED, id, correlation), token);
            revoked = true;
        }, ct);
        return revoked;
    }
}
