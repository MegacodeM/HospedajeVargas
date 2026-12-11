using System.ComponentModel.DataAnnotations;
using Hv.Identity.Contracts;
using Hv.Identity.Domain;
using Microsoft.AspNetCore.Identity;

namespace Hv.Identity.Application;

public sealed class InitialAdministrator(IAuthenticationStore store, IPasswordHasher<HvUser> hasher) : IInitialAdministrator
{
    public async Task<InitialAdministratorResult> CreateIfAbsentAsync(string name, string email, string password, CancellationToken cancellationToken = default)
    {
        if (!store.InTransaction) throw new InvalidOperationException("La inicialización requiere una transacción compartida.");
        name = name.Trim(); email = email.Trim();
        if (name.Length is < 1 or > 120 || email.Length is < 1 or > 254 || !new EmailAddressAttribute().IsValid(email) || !PasswordLengthValidator.IsValidLength(password))
            throw new ArgumentException("Datos del administrador inicial no válidos.");
        await store.LockAdminGuardAsync(cancellationToken);
        var adminRole = await store.GetRoleIdAsync("ADMIN", cancellationToken);
        if (await store.AnyAdminAsync(cancellationToken)) return new(false, null);
        var normalized = email.Normalize().ToUpperInvariant();
        var user = new HvUser { Id = Guid.NewGuid(), Name = name, Email = email, UserName = email,
            NormalizedEmail = normalized, NormalizedUserName = normalized, CreatedAt = DateTimeOffset.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString(), ConcurrencyStamp = Guid.NewGuid().ToString() };
        user.PasswordHash = hasher.HashPassword(user, password);
        store.AddUser(user, adminRole);
        await store.SaveAsync(cancellationToken);
        return new(true, user.Id);
    }
}
