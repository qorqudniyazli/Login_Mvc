namespace Login_Mvc.ViewModels;

public static class EmailRules
{
    // Yalnız ASCII: böyük-kiçik hərf müqayisəsi tətbiqdə və bazada eyni nəticəni versin.
    public const string Pattern = @"[A-Za-z0-9.!#$%&'*+/=?^_`{|}~\-]+@[A-Za-z0-9\-]+(\.[A-Za-z0-9\-]+)+";
    public const string Message = "E-poçtu tam yaz, məsələn ad@example.com";

    public static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
