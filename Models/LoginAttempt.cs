namespace Login_Mvc.Models;

/// <summary>
/// Bir e-poçt üzrə ardıcıl uğursuz cəhdlər. Hesabın mövcud olub-olmaması
/// bilinməsin deyə qeydiyyatda olmayan e-poçtlar üçün də yazılır.
/// </summary>
public class LoginAttempt
{
    public required string EmailNormalized { get; set; }
    public int AttemptCount { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
