using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Login_Mvc.Services;

public enum PasswordLevel { Weak, Almost, Strong }

/// <summary>Hint: sahənin altındakı ipucu ilə eyni mətn. RejectText: şifrə atılanda serverin cavabı.</summary>
public sealed record PasswordCheck(PasswordLevel Level, string Hint, string RejectText);

/// <summary>
/// Qayda: ən azı 12 simvol, böyük hərf, rəqəm və xüsusi simvol. Çox tanış şifrələr rədd olunur.
/// Yazarkən görünən ipucu ilə serverin qərarı eyni olsun deyə wwwroot/js/mizrab.js faylındakı rate() ilə birlikdə dəyişin.
/// </summary>
public static partial class PasswordStrength
{
    public const int MinLength = 12;
    public const int MaxLength = 64;

    // Tanış hissələr: "parol", "salam", "qwerty", 1234..., illər, təkrarlanan simvollar.
    [GeneratedRegex(@"(p[a@]ss?w[o0]rd|parol|[sş]ifr[eə]|qwerty|asdf|zxcv|admin|salam|bak[uı]|azerbaijan|az[eə]rbaycan|abc|0?1234?5?6?7?8?9?0?|(19|20)[0-9][0-9]|(.)\3{2,})",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Common();

    public static PasswordCheck Check(string password)
    {
        if (IsCommon(password))
            return new(PasswordLevel.Weak, "Çox tanış şifrədir. Başqa şifrə yarat.",
                "Atıldı: çox tanış şifrədir. Başqa şifrə yarat.");

        var missing = Missing(password);
        if (missing.Count == 0) return new(PasswordLevel.Strong, "Güclüdür.", "");

        var level = password.Length >= 9 && missing.Count == 1 ? PasswordLevel.Almost : PasswordLevel.Weak;
        var hint = $"Çatmır: {string.Join(", ", missing)}.";
        return new(level, hint, $"Atıldı. {hint}");
    }

    // Tanış hissələr çıxılandan sonra az şey qalır və ya uzun şifrə bir neçə simvolun təkrarıdır.
    private static bool IsCommon(string password)
    {
        var rest = Common().Replace(password, "");
        if (rest.Length < password.Length && rest.Length < 8) return true;

        // JS-də "İ" kiçildikdə iki simvol olur ("i" və nöqtə).
        var unique = rest.Replace("İ", "i\u0307").ToLowerInvariant().EnumerateRunes().Distinct().Count();
        return password.Length >= MinLength && unique < 6;
    }

    private static List<string> Missing(string password)
    {
        var missing = new List<string>();
        if (password.Length < MinLength) missing.Add($"{MinLength - password.Length} simvol");
        if (!password.EnumerateRunes().Any(r => Rune.GetUnicodeCategory(r) == UnicodeCategory.UppercaseLetter)) missing.Add("böyük hərf");
        if (!password.Any(char.IsAsciiDigit)) missing.Add("rəqəm");
        if (!password.EnumerateRunes().Any(IsSymbol)) missing.Add("xüsusi simvol");
        return missing;
    }

    // Hərf, hərf işarəsi, rəqəm və boşluq olmayan hər şey.
    private static bool IsSymbol(Rune r) =>
        !Rune.IsWhiteSpace(r) && Rune.GetUnicodeCategory(r) is not (
            UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.ModifierLetter or UnicodeCategory.OtherLetter
            or UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark
            or UnicodeCategory.DecimalDigitNumber or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber);
}
