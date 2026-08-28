using System.Text.Json.Serialization;

namespace ProgramRegistration.Backend.Application.FamilyProfiles;

public sealed record FamilyProfileDto
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("org_id")]
    public string? OrgId { get; init; }

    [JsonPropertyName("primary_contact_id")]
    public string? PrimaryContactId { get; init; }

    [JsonPropertyName("address")]
    public string Address { get; init; } = string.Empty;

    [JsonPropertyName("city")]
    public string City { get; init; } = string.Empty;

    [JsonPropertyName("province_state")]
    public string ProvinceState { get; init; } = string.Empty;

    [JsonPropertyName("postal_zip")]
    public string PostalZip { get; init; } = string.Empty;
}

public sealed record FamilyMemberDto
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("person_id")]
    public string? PersonId { get; init; }

    [JsonPropertyName("user_id")]
    public string? UserId { get; init; }

    [JsonPropertyName("first_name")]
    public string FirstName { get; init; } = string.Empty;

    [JsonPropertyName("last_name")]
    public string LastName { get; init; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; init; } = string.Empty;

    [JsonPropertyName("phone")]
    public string Phone { get; init; } = string.Empty;

    [JsonPropertyName("date_of_birth")]
    public string? DateOfBirth { get; init; }

    [JsonPropertyName("person_type")]
    public string PersonType { get; init; } = "adult";

    [JsonPropertyName("role")]
    public string Role { get; init; } = "guardian";

    [JsonPropertyName("is_primary_contact")]
    public bool IsPrimaryContact { get; init; }

    [JsonPropertyName("is_emergency_contact")]
    public bool IsEmergencyContact { get; init; }

    [JsonPropertyName("emergency_priority")]
    public int? EmergencyPriority { get; init; }
}

public sealed record FamilyProfileLoadResponseDto
{
    [JsonPropertyName("family")]
    public FamilyProfileDto? Family { get; init; }

    [JsonPropertyName("members")]
    public List<FamilyMemberDto> Members { get; init; } = [];

    [JsonPropertyName("primaryContactId")]
    public string? PrimaryContactId { get; init; }

    [JsonPropertyName("error")]
    public string? Error { get; init; }
}

public sealed record FamilyProfileSaveRequestDto
{
    [JsonPropertyName("family")]
    public FamilyProfileDto Family { get; init; } = new();

    [JsonPropertyName("members")]
    public List<FamilyMemberDto> Members { get; init; } = [];
}

public sealed record FamilyProfileSaveResponseDto
{
    [JsonPropertyName("family")]
    public FamilyProfileDto? Family { get; init; }

    [JsonPropertyName("members")]
    public List<FamilyMemberDto> Members { get; init; } = [];

    [JsonPropertyName("error")]
    public string? Error { get; init; }
}

public sealed record RemoveFamilyMemberRequestDto
{
    [JsonPropertyName("familyId")]
    public string FamilyId { get; init; } = string.Empty;

    [JsonPropertyName("memberId")]
    public string? MemberId { get; init; }

    [JsonPropertyName("personId")]
    public string? PersonId { get; init; }
}