using Login_Mvc.Models;
using Microsoft.EntityFrameworkCore;

namespace Login_Mvc.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const string UniqueEmailIndex = "ux_users_email_normalized";

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<LoginAttempt> LoginAttempts => Set<LoginAttempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(user =>
        {
            user.ToTable("users");
            user.Property(u => u.Id).HasColumnName("id").ValueGeneratedNever();
            user.Property(u => u.Email).HasColumnName("email").HasMaxLength(254);
            // COLLATE "C": nəticə bazanın dil ayarından asılı olmasın
            // (Azərbaycan və türk dillərində "I" hərfi "ı" olur, "i" yox).
            user.Property(u => u.EmailNormalized)
                .HasColumnName("email_normalized")
                .HasMaxLength(254)
                .HasComputedColumnSql("lower(email COLLATE \"C\")", stored: true);
            user.Property(u => u.PasswordHash).HasColumnName("password_hash").HasMaxLength(256);
            user.Property(u => u.CreatedAt).HasColumnName("created_at");
            user.HasIndex(u => u.EmailNormalized).IsUnique().HasDatabaseName(UniqueEmailIndex);
        });

        modelBuilder.Entity<LoginAttempt>(attempt =>
        {
            attempt.ToTable("login_attempts");
            attempt.HasKey(a => a.EmailNormalized);
            attempt.Property(a => a.EmailNormalized).HasColumnName("email_normalized").HasMaxLength(254);
            attempt.Property(a => a.AttemptCount).HasColumnName("attempt_count");
            attempt.Property(a => a.ExpiresAt).HasColumnName("expires_at");
            attempt.HasIndex(a => a.ExpiresAt).HasDatabaseName("ix_login_attempts_expires_at");
        });
    }
}
