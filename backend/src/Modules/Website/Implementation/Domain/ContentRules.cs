using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Hv.Website.Contracts;

namespace Hv.Website.Domain;

public static partial class ContentRules
{
    public static string PolicyComplement(string? value)
    {
        var text = Text(value, 4000);
        return text is "Para más información, comuníquese con el hospedaje."
            or "Gracias por elegir nuestro hospedaje."
            or "Consulte las condiciones antes de reservar."
            ? text : throw new ContentFault(400);
    }
    public static string Text(string? value, int max, bool required = true)
    {
        var text = value?.Trim() ?? throw new ContentFault(400);
        if ((required && text.Length == 0) || text.Length > max || text.IndexOfAny(['<', '>']) >= 0 ||
            text.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')) || UnsafeScheme().IsMatch(text)) throw new ContentFault(400);
        return text;
    }
    [GeneratedRegex(@"\b(?:javascript|vbscript|data|file)\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UnsafeScheme();
    public static ContactEdit Contact(ContactEdit edit)
    {
        var email = edit.Email?.Trim();
        var phone = edit.Phone?.Trim();
        if ((phone is null && email is null) || (email != null && (email.Length > 254 || !new EmailAddressAttribute().IsValid(email) || email.Any(c => char.IsControl(c) || c is '<' or '>'))) ||
            (phone != null && (phone.Length is 0 or > 30 || !phone.Any(char.IsAsciiDigit) || phone.Any(c => !char.IsAsciiDigit(c) && !" +()-".Contains(c))))) throw new ContentFault(400);
        return edit with { Email = email, Phone = phone, LocationText = Text(edit.LocationText, 300) };
    }
    public static void Version(long version) { if (version <= 0) throw new ContentFault(400); }
}
