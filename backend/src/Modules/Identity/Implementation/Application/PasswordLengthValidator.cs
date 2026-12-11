using Hv.Identity.Domain;
using Microsoft.AspNetCore.Identity;

namespace Hv.Identity.Application;

// El contrato admite frases sin modificar espacios ni imponer reglas adicionales no aprobadas.
public sealed class PasswordLengthValidator : IPasswordValidator<HvUser>
{
    public static bool IsValidLength(string? password) => password is { Length: >= 12 and <= 128 };

    public Task<IdentityResult> ValidateAsync(UserManager<HvUser> manager, HvUser user, string? password)
    {
        var result = IsValidLength(password)
            ? IdentityResult.Success
            : IdentityResult.Failed(new IdentityError { Code = "PASSWORD_LENGTH", Description = "La contraseña debe tener entre 12 y 128 caracteres." });
        return Task.FromResult(result);
    }
}
