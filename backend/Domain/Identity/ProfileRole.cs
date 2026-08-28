namespace ProgramRegistration.Backend.Domain.Identity;

public static class ProfileRole
{
    public const string PlatformAdmin = "platform_admin";
    public const string OrgAdmin = "org_admin";
    public const string OrgStaff = "org_staff";
    public const string Registrant = "registrant";

    public static bool IsStaff(string? role)
    {
        return role is PlatformAdmin or OrgAdmin or OrgStaff;
    }
}