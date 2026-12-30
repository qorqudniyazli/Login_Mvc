using System.Security.Claims;
using Login_Mvc.Models;
using Login_Mvc.Services;
using Login_Mvc.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Login_Mvc.Controllers;

public class AccountController(AccountService accounts) : Controller
{
    public const string RateLimitPolicy = "auth-posts";
    private const string WrongText = "Atıldı: şifrə uyğun gəlmir. Yenidən yaz.";

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        User.Identity?.IsAuthenticated == true
            ? LocalRedirect(SafeReturnUrl(returnUrl))
            : View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return InvalidForm(model);

        var result = await accounts.LoginAsync(model.Email!, model.Password!, ct);
        switch (result.Status)
        {
            case LoginStatus.Success:
                await SignInAsync(result.User!);
                return Success("Daxil oldun", SafeReturnUrl(model.ReturnUrl));

            case LoginStatus.WrongPassword when result.AttemptsLeft > 0:
                return Failure(model, StatusCodes.Status401Unauthorized, new AuthResponse(
                    AuthOutcomes.WrongPassword, WrongText + (result.AttemptsLeft <= 2 ? $" Qalan cəhd: {result.AttemptsLeft}." : ""))
                    { AttemptsLeft = result.AttemptsLeft });

            // Son cəhd də səhvdir: nəticə "səhv şifrə"dir, amma növbəti cəhd artıq bloklanacaq.
            case LoginStatus.WrongPassword:
                return Failure(model, StatusCodes.Status401Unauthorized, new AuthResponse(
                    AuthOutcomes.WrongPassword, $"Atıldı: şifrə uyğun gəlmir. {LockedText(result.RetryAfter)}")
                    { AttemptsLeft = 0, RetryAfterSeconds = Seconds(result.RetryAfter) });

            default:
                Response.Headers.RetryAfter = Seconds(result.RetryAfter).ToString();
                return Failure(model, StatusCodes.Status429TooManyRequests, new AuthResponse(
                    AuthOutcomes.Locked, LockedText(result.RetryAfter))
                    { AttemptsLeft = 0, RetryAfterSeconds = Seconds(result.RetryAfter) });
        }
    }

    [HttpGet]
    public IActionResult Register() =>
        User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Home") : View(new RegisterViewModel());

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return InvalidForm(model);

        var check = PasswordStrength.Check(model.Password!);
        if (check.Level != PasswordLevel.Strong)
            return FieldFailure(model, StatusCodes.Status400BadRequest, AuthOutcomes.WeakPassword, nameof(model.Password),
                check.RejectText);

        var user = await accounts.RegisterAsync(model.Email!, model.Password!, ct);
        if (user is null)
            return FieldFailure(model, StatusCodes.Status409Conflict, AuthOutcomes.DuplicateEmail, nameof(model.Email),
                "Bu e-poçtla artıq hesab var. Daxil ol.");

        await SignInAsync(user);
        return Success("Hesab hazırdır", Url.Action("Index", "Home")!);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    private Task SignInAsync(AppUser user)
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Email)],
            CookieAuthenticationDefaults.AuthenticationScheme);

        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    // Skript "Accept: application/json" göndərirsə JSON, adi formada isə səhifə qaytarılır.
    private IActionResult Success(string message, string redirectUrl) =>
        Request.WantsJson()
            ? Json(new AuthResponse(AuthOutcomes.Success, message) { RedirectUrl = redirectUrl })
            : LocalRedirect(redirectUrl);

    private IActionResult FieldFailure(object model, int statusCode, string outcome, string field, string text) =>
        Failure(model, statusCode, new AuthResponse(outcome, text)
        {
            Errors = new Dictionary<string, string[]> { [field] = [text] }
        });

    private IActionResult InvalidForm(object model) =>
        Failure(model, StatusCodes.Status400BadRequest, new AuthResponse(AuthOutcomes.Invalid, "Məlumatları yoxla.")
        {
            Errors = ModelState.Where(e => e.Value!.Errors.Count > 0)
                .ToDictionary(e => e.Key, e => e.Value!.Errors.Select(x => x.ErrorMessage).ToArray())
        });

    private IActionResult Failure(object model, int statusCode, AuthResponse response)
    {
        Response.StatusCode = statusCode;
        if (Request.WantsJson()) return Json(response);

        ViewData["Auth"] = response;
        return View(model);
    }

    private string SafeReturnUrl(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Action("Index", "Home")!;

    private static int Seconds(TimeSpan time) => Math.Max(1, (int)Math.Ceiling(time.TotalSeconds));

    private static string LockedText(TimeSpan time) =>
        $"Cəhd limiti doldu. {Math.Max(1, (int)Math.Ceiling(time.TotalMinutes))} dəqiqə sonra yenidən yoxla.";
}
