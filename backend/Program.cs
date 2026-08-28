using ProgramRegistration.Backend.Application.FamilyProfiles;
using ProgramRegistration.Backend.Application.Auth;
using ProgramRegistration.Backend.Auth;
using ProgramRegistration.Backend.Infrastructure.Auth;
using ProgramRegistration.Backend.Infrastructure.FamilyProfiles;
using ProgramRegistration.Backend.Routes;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient<ISessionLandingPathService, SupabaseSessionLandingPathService>();
builder.Services.AddHttpClient<IFamilyProfileService, SupabaseFamilyProfileService>();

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

app.MapGet("/api/auth/session-home-path", async (HttpContext httpContext, ISessionLandingPathService sessionLandingPathService, CancellationToken cancellationToken) =>
{
    var bearerToken = GetBearerToken(httpContext);
    if (bearerToken is null)
    {
        return Results.Unauthorized();
    }

    var path = await sessionLandingPathService.ResolveAsync(bearerToken, cancellationToken);
    return path is null ? Results.Unauthorized() : Results.Ok(new { path });
});

app.MapGet("/api/family-profile", async (HttpContext httpContext, IFamilyProfileService familyProfileService, CancellationToken cancellationToken) =>
{
    var bearerToken = GetBearerToken(httpContext);
    if (bearerToken is null)
    {
        return Results.Unauthorized();
    }

    var result = await familyProfileService.LoadAsync(bearerToken, cancellationToken);
    return Results.Ok(result);
});

app.MapPost("/api/family-profile", async (HttpContext httpContext, FamilyProfileSaveRequestDto request, IFamilyProfileService familyProfileService, CancellationToken cancellationToken) =>
{
    var bearerToken = GetBearerToken(httpContext);
    if (bearerToken is null)
    {
        return Results.Unauthorized();
    }

    var result = await familyProfileService.SaveAsync(bearerToken, request, cancellationToken);
    return Results.Ok(result);
});

app.MapPost("/api/family-profile/remove-member", async (HttpContext httpContext, RemoveFamilyMemberRequestDto request, IFamilyProfileService familyProfileService, CancellationToken cancellationToken) =>
{
    var bearerToken = GetBearerToken(httpContext);
    if (bearerToken is null)
    {
        return Results.Unauthorized();
    }

    var error = await familyProfileService.RemoveFamilyMemberAsync(bearerToken, request, cancellationToken);
    return error is null ? Results.NoContent() : Results.BadRequest(new { error });
});

app.MapFallbackToFile("index.html");

app.Run();

static string? GetBearerToken(HttpContext context)
{
    if (!context.Request.Headers.TryGetValue("Authorization", out var authorizationValues))
    {
        return null;
    }

    var authorization = authorizationValues.ToString();
    return authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
        ? authorization[7..].Trim()
        : null;
}