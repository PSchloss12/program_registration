using ProgramRegistration.Backend.Domain.Identity;
using ProgramRegistration.Backend.Routes;

namespace ProgramRegistration.Backend.Application.Navigation;

public static class AuthRedirectPolicy
{
    public static string GetRoleHomePath(string? role)
    {
        return ProfileRole.IsStaff(role) ? AppRoutes.StaffDashboard : AppRoutes.RegistrantOnboarding;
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