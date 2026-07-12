using ProgramRegistration.Backend.Routes;

namespace ProgramRegistration.Backend.Auth;

public static class AuthRedirects
{
    public static bool IsStaffRole(string? role)
    {
        return role is "platform_admin" or "org_admin" or "org_staff";
    }

    public static string GetRoleHomePath(string? role)
    {
        return IsStaffRole(role) ? AppRoutes.StaffDashboard : AppRoutes.RegistrantOnboarding;
    }

    public static string SanitizeNextPath(string? nextPath, string fallback)
    {
        if (string.IsNullOrWhiteSpace(nextPath))
        {
            return fallback;
        }

        if (!nextPath.StartsWith('/'))
        {
            return fallback;
        }

        if (nextPath.StartsWith("//", StringComparison.Ordinal))
        {
            return fallback;
        }

        return nextPath;
    }

    public static string GetDefaultRedirectForPath(string pathname)
    {
        return pathname.StartsWith("/staff", StringComparison.Ordinal)
            ? AppRoutes.StaffDashboard
            : AppRoutes.RegistrantOnboarding;
    }
}