using ProgramRegistration.Backend.Auth;
using ProgramRegistration.Backend.Routes;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];

        if (allowedOrigins.Length == 0)
        {
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
            return;
        }

        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors("frontend");
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/healthz", () => Results.Ok(new
{
    status = "ok",
    service = "program-registration-backend",
    version = "0.1.0",
}));

app.MapGet("/api/routes", () => Results.Ok(AppRoutes.GetAllRoutes()));

app.MapGet("/api/auth/home-path", (string? role) => Results.Ok(new
{
    role,
    path = AuthRedirects.GetRoleHomePath(role),
}));

app.MapGet("/api/auth/sanitize-next", (string? nextPath, string fallback) => Results.Ok(new
{
    nextPath,
    fallback,
    path = AuthRedirects.SanitizeNextPath(nextPath, fallback),
}));

app.MapGet("/api/auth/default-redirect", (string pathname) => Results.Ok(new
{
    pathname,
    path = AuthRedirects.GetDefaultRedirectForPath(pathname),
}));

app.MapFallbackToFile("index.html");

app.Run();