namespace Login_Mvc.Services;

public static class HttpRequestExtensions
{
    public static bool WantsJson(this HttpRequest request) =>
        request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
}
