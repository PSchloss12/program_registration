namespace ProgramRegistration.Backend.Application.FamilyProfiles;

public interface IFamilyProfileService
{
    Task<FamilyProfileLoadResponseDto> LoadAsync(string bearerToken, CancellationToken cancellationToken = default);

    Task<FamilyProfileSaveResponseDto> SaveAsync(string bearerToken, FamilyProfileSaveRequestDto request, CancellationToken cancellationToken = default);

    Task<string?> RemoveFamilyMemberAsync(string bearerToken, RemoveFamilyMemberRequestDto request, CancellationToken cancellationToken = default);
}