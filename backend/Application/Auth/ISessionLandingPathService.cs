namespace ProgramRegistration.Backend.Application.Auth;

public interface ISessionLandingPathService
{
    Task<string?> ResolveAsync(string bearerToken, CancellationToken cancellationToken = default);
}