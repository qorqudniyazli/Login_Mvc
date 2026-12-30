namespace Login_Mvc.Models;

public class AppUser
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    /// <summary>İstifadəçinin yazdığı kimi.</summary>
    public required string Email { get; set; }

    /// <summary>Bazanın özü hesablayır (kiçik hərflərlə); unikal indeks bu sütundadır.</summary>
    public string EmailNormalized { get; private set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }
}
