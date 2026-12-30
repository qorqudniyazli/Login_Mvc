namespace Login_Mvc.ViewModels;

/// <summary>Kartın bir halının (giriş və ya qeydiyyat) mətnləri və ünvanı.</summary>
public sealed record MizrabText(
    string Title, string Ttl, string Sub, string Send, string Wait, string Done, string Ask, string Swap, string Url);

/// <summary>Views/Shared/_MizrabCard.cshtml üçün model. Mode: "up" qeydiyyat, "in" giriş.</summary>
public sealed class MizrabCardViewModel
{
    public required string Mode { get; init; }
    public required string LoginUrl { get; init; }
    public required string RegisterUrl { get; init; }
    public string? Email { get; init; }
    public string? ReturnUrl { get; init; }
    public string? EmailError { get; init; }
    public string? PasswordError { get; init; }

    public IReadOnlyDictionary<string, MizrabText> Texts => new Dictionary<string, MizrabText>
    {
        ["up"] = new("Qeydiyyat | Mizrab", "Mizraba qoşul", "Tar müəllimini tap, bu axşam başla.",
            "Hesab yarat", "Hesab yaradılır", "Hesab hazırdır", "Hesabın var?", "Daxil ol", RegisterUrl),
        ["in"] = new("Giriş | Mizrab", "Yenidən xoş gəldin", "Dərsinə qaldığın yerdən davam et.",
            "Daxil ol", "Yoxlanılır", "Daxil oldun", "Hesabın yoxdur?", "Qeydiyyatdan keç", LoginUrl),
    };

    public MizrabText Text => Texts[Mode];
    public MizrabText Other => Texts[Mode == "up" ? "in" : "up"];
}
