using System.ComponentModel.DataAnnotations;

namespace Login_Mvc.Services;

public class LoginLimitOptions
{
    public const string Section = "LoginLimits";

    [Range(1, 100)] public int MaxFailedAttempts { get; set; } = 5;
    [Range(1, 1440)] public int LockoutMinutes { get; set; } = 15;
    [Range(1, 10000)] public int PostsPerMinutePerIp { get; set; } = 30;
}
