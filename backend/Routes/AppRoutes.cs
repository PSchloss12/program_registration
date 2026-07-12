namespace ProgramRegistration.Backend.Routes;

public static class AppRoutes
{
    public const string Home = "/";
    public const string SignIn = "/sign-in";
    public const string SignUp = "/sign-up";
    public const string MagicLink = "/magic-link";
    public const string ResetPassword = "/reset-password";
    public const string Oauth = "/oauth";
    public const string Invite = "/invite";
    public const string Callback = "/callback";
    public const string RegistrantOnboarding = "/onboarding";
    public const string StaffDashboard = "/staff/dashboard";
    public const string StaffAcceptInvite = "/staff/accept-invite";

    public static object GetAllRoutes() => new
    {
        home = Home,
        signIn = SignIn,
        signUp = SignUp,
        magicLink = MagicLink,
        resetPassword = ResetPassword,
        oauth = Oauth,
        invite = Invite,
        callback = Callback,
        registrantOnboarding = RegistrantOnboarding,
        staffDashboard = StaffDashboard,
        staffAcceptInvite = StaffAcceptInvite,
    };
}