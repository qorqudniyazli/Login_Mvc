using Login_Mvc.Data;
using Login_Mvc.Models;
using Login_Mvc.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Login_Mvc.Services;

public enum LoginStatus { Success, WrongPassword, Locked }

public record LoginResult(LoginStatus Status, AppUser? User = null, int AttemptsLeft = 0, TimeSpan RetryAfter = default);

public class AccountService(
    AppDbContext db,
    IPasswordHasher<AppUser> hasher,
    IOptions<LoginLimitOptions> options,
    TimeProvider clock)
{
    // Hesab olmayanda da hash yoxlanılır ki, cavabın müddəti hesabın olub-olmadığını göstərməsin.
    private static readonly AppUser DummyUser = new() { Email = "" };
    private static readonly string DummyHash = new PasswordHasher<AppUser>().HashPassword(DummyUser, Guid.NewGuid().ToString());

    /// <summary>Yeni hesab yaradır. E-poçt tutulubsa, null qaytarır.</summary>
    public async Task<AppUser?> RegisterAsync(string email, string password, CancellationToken ct)
    {
        var user = new AppUser { Email = email.Trim(), CreatedAt = clock.GetUtcNow() };
        user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(ct);
            return user;
        }
        // Qərarı baza verir: eyni anda gələn iki qeydiyyatdan yalnız biri keçir.
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: AppDbContext.UniqueEmailIndex
        })
        {
            return null;
        }
    }

    public async Task<LoginResult> LoginAsync(string email, string password, CancellationToken ct)
    {
        var normalized = EmailRules.Normalize(email);
        var max = options.Value.MaxFailedAttempts;

        // Cəhd şifrə yoxlanmazdan ƏVVƏL sayılır, yoxsa paralel sorğular limiti keçə bilər.
        var attempt = await CountAttemptAsync(normalized, max, ct);
        var retryAfter = attempt.ExpiresAt - clock.GetUtcNow();
        if (attempt.AttemptCount > max)
            return new LoginResult(LoginStatus.Locked, RetryAfter: retryAfter);

        var user = await db.Users.SingleOrDefaultAsync(u => u.EmailNormalized == normalized, ct);
        var check = hasher.VerifyHashedPassword(user ?? DummyUser, user?.PasswordHash ?? DummyHash, password);

        if (user is null || check == PasswordVerificationResult.Failed)
            return new LoginResult(LoginStatus.WrongPassword, AttemptsLeft: max - attempt.AttemptCount, RetryAfter: retryAfter);

        if (check == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, password);
            await db.SaveChangesAsync(ct);
        }

        // Uğurlu girişdə sayğac sıfırlanır; vaxtı keçmiş köhnə sətirlər də silinir.
        var now = clock.GetUtcNow();
        await db.LoginAttempts
            .Where(a => a.EmailNormalized == normalized || a.ExpiresAt <= now)
            .ExecuteDeleteAsync(ct);

        return new LoginResult(LoginStatus.Success, user);
    }

    /// <summary>Sayğacı bir atomar sorğu ilə artırır. Limit dolandan sonra blokun vaxtı uzanmır.</summary>
    private async Task<LoginAttempt> CountAttemptAsync(string normalizedEmail, int max, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var expires = now.AddMinutes(options.Value.LockoutMinutes);

        var rows = await db.LoginAttempts.FromSql($"""
            INSERT INTO login_attempts AS a (email_normalized, attempt_count, expires_at)
            VALUES ({normalizedEmail}, 1, {expires})
            ON CONFLICT (email_normalized) DO UPDATE SET
                attempt_count = CASE WHEN a.expires_at <= {now} THEN 1
                                     ELSE LEAST(a.attempt_count + 1, {max} + 1) END,
                expires_at    = CASE WHEN a.expires_at > {now} AND a.attempt_count >= {max} THEN a.expires_at
                                     ELSE {expires} END
            RETURNING email_normalized, attempt_count, expires_at
            """).AsNoTracking().ToListAsync(ct);

        return rows.Single();
    }
}
