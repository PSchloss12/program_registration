using ProgramRegistration.Backend.Application.Navigation;
using ProgramRegistration.Backend.Domain.Identity;

namespace ProgramRegistration.Backend.Auth;

public static class AuthRedirects
{
    public static bool IsStaffRole(string? role)
    {
        return ProfileRole.IsStaff(role);
    }

    public static string GetRoleHomePath(string? role)
    {
        return AuthRedirectPolicy.GetRoleHomePath(role);
    }

    public static string SanitizeNextPath(string? nextPath, string fallback)
    {
        return AuthRedirectPolicy.SanitizeNextPath(nextPath, fallback);
    }

    public static string GetDefaultRedirectForPath(string pathname)
    {
        return AuthRedirectPolicy.GetDefaultRedirectForPath(pathname);
    }
}