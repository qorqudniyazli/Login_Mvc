namespace Login_Mvc.ViewModels;

/// <summary>Skriptin (animasiyanın) oxuduğu nəticələr.</summary>
public static class AuthOutcomes
{
    public const string Success = "success";
    public const string WeakPassword = "weakPassword";
    public const string WrongPassword = "wrongPassword";
    public const string Locked = "locked";
    public const string DuplicateEmail = "duplicateEmail";
    public const string Invalid = "invalid";
}

public record AuthResponse(string Outcome, string Message)
{
    public IDictionary<string, string[]>? Errors { get; init; }
    public string? RedirectUrl { get; init; }
    public int? AttemptsLeft { get; init; }
    public int? RetryAfterSeconds { get; init; }
}
