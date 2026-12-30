using System.Threading.RateLimiting;
using Login_Mvc.Controllers;
using Login_Mvc.Data;
using Login_Mvc.Models;
using Login_Mvc.Services;
using Login_Mvc.ViewModels;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Lokalda user-secrets, serverdə ConnectionStrings__Default mühit dəyişəni.
var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "Connection string tapılmadı. Lokalda: dotnet user-secrets set \"ConnectionStrings:Default\" \"...\". " +
        "Serverdə: ConnectionStrings__Default mühit dəyişəni. Ətraflı: README.md");

builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));

builder.Services.AddOptions<LoginLimitOptions>()
    .BindConfiguration(LoginLimitOptions.Section)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddScoped<AccountService>();

// Bütün POST formalarında anti-forgery token yoxlanılır.
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var securePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
builder.Services.AddAntiforgery(o => o.Cookie.SecurePolicy = securePolicy);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.LogoutPath = "/Account/Logout";
        o.Cookie.Name = "login_mvc_auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.SecurePolicy = securePolicy;
        o.ExpireTimeSpan = TimeSpan.FromDays(14);
        o.SlidingExpiration = true;
    });

// E-poçt üzrə limitə əlavə: bir IP-dən dəqiqədə göndərilən giriş/qeydiyyat sorğularının sayı.
var postsPerMinute = builder.Configuration.GetSection(LoginLimitOptions.Section).Get<LoginLimitOptions>()?.PostsPerMinutePerIp
    ?? new LoginLimitOptions().PostsPerMinutePerIp;
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(AccountController.RateLimitPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = postsPerMinute, Window = TimeSpan.FromMinutes(1) }));
    o.OnRejected = async (context, ct) =>
    {
        const string message = "Çox sayda sorğu göndərildi. Bir dəqiqə sonra yenidən yoxla.";
        var response = context.HttpContext.Response;
        response.Headers.RetryAfter = "60";
        if (context.HttpContext.Request.WantsJson())
            await response.WriteAsJsonAsync(new AuthResponse(AuthOutcomes.Locked, message) { RetryAfterSeconds = 60 }, ct);
        else
        {
            response.ContentType = "text/plain; charset=utf-8";
            await response.WriteAsync(message, ct);
        }
    };
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();

app.Run();
