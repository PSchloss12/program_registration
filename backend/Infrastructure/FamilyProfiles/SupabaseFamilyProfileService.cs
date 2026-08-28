using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProgramRegistration.Backend.Application.FamilyProfiles;

namespace ProgramRegistration.Backend.Infrastructure.FamilyProfiles;

public sealed class SupabaseFamilyProfileService(HttpClient httpClient, IConfiguration configuration) : IFamilyProfileService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
    };

    public async Task<FamilyProfileLoadResponseDto> LoadAsync(string bearerToken, CancellationToken cancellationToken = default)
    {
        var configError = GetSupabaseConfigurationError();
        if (configError is not null)
        {
            return new FamilyProfileLoadResponseDto { Error = configError };
        }

        var currentUserId = await GetCurrentUserIdAsync(bearerToken, cancellationToken);
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return new FamilyProfileLoadResponseDto { Error = "Unable to resolve the current Supabase user." };
        }

        var currentPerson = await GetSingleAsync<PersonRow>(bearerToken, $"persons?select=id,user_id,first_name,last_name,email,phone,date_of_birth,person_type&user_id=eq.{Uri.EscapeDataString(currentUserId)}&limit=1", cancellationToken);
        if (currentPerson is null)
        {
            return new FamilyProfileLoadResponseDto { Family = null, Members = [], PrimaryContactId = null, Error = null };
        }

        var memberships = await GetListAsync<FamilyMembershipRow>(bearerToken, $"family_members?select=id,family_id,person_id,role,is_primary_contact,is_emergency_contact,emergency_priority&person_id=eq.{Uri.EscapeDataString(currentPerson.Id)}", cancellationToken);
        var familyIds = memberships
            .Select(membership => membership.FamilyId)
            .Where(familyId => !string.IsNullOrWhiteSpace(familyId))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        FamilyRow? family = null;
        if (familyIds.Length > 0)
        {
            var familyFilter = string.Join(',', familyIds.Select(familyId => Uri.EscapeDataString(familyId)));
            family = await GetSingleAsync<FamilyRow>(bearerToken, $"families?select=id,org_id,primary_contact_id,address,city,province_state,postal_zip&id=in.({familyFilter})&limit=1", cancellationToken);
        }
        else
        {
            family = await GetSingleAsync<FamilyRow>(bearerToken, $"families?select=id,org_id,primary_contact_id,address,city,province_state,postal_zip&primary_contact_id=eq.{Uri.EscapeDataString(currentPerson.Id)}&limit=1", cancellationToken);
        }

        if (family is null)
        {
            return new FamilyProfileLoadResponseDto
            {
                Family = CreateEmptyFamilyProfile(currentPerson.Id),
                Members = [CreatePrimaryMember(currentPerson)],
                PrimaryContactId = currentPerson.Id,
                Error = null,
            };
        }

        var memberIds = memberships.Select(membership => membership.PersonId).Where(personId => !string.IsNullOrWhiteSpace(personId)).Distinct(StringComparer.Ordinal).ToArray();
        var people = memberIds.Length > 0
            ? await GetListAsync<PersonRow>(bearerToken, $"persons?select=id,user_id,first_name,last_name,email,phone,date_of_birth,person_type&id=in.({string.Join(',', memberIds.Select(personId => Uri.EscapeDataString(personId)))})", cancellationToken)
            : [];

        var peopleMap = people.ToDictionary(person => person.Id, person => person, StringComparer.Ordinal);

        var members = memberships.Select(membership => CreateFamilyMember(membership, peopleMap)).ToList();
        if (members.Count == 0)
        {
            members.Add(CreatePrimaryMember(currentPerson));
        }

        return new FamilyProfileLoadResponseDto
        {
            Family = MapFamily(family),
            Members = members,
            PrimaryContactId = family.PrimaryContactId ?? currentPerson.Id,
            Error = null,
        };
    }

    public async Task<FamilyProfileSaveResponseDto> SaveAsync(string bearerToken, FamilyProfileSaveRequestDto request, CancellationToken cancellationToken = default)
    {
        var configError = GetSupabaseConfigurationError();
        if (configError is not null)
        {
            return new FamilyProfileSaveResponseDto { Error = configError };
        }

        if (string.IsNullOrWhiteSpace(request.Family.OrgId))
        {
            return new FamilyProfileSaveResponseDto
            {
                Error = "A family requires an organization context before it can be saved.",
            };
        }

        var normalizedMembers = request.Members.Where(member => HasAnyMemberContent(member)).ToList();
        if (normalizedMembers.Count == 0)
        {
            return new FamilyProfileSaveResponseDto
            {
                Error = "Add at least one family member before saving.",
            };
        }

        var currentUserId = await GetCurrentUserIdAsync(bearerToken, cancellationToken);
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            return new FamilyProfileSaveResponseDto { Error = "Unable to resolve the current Supabase user." };
        }

        var currentPerson = await GetSingleAsync<PersonRow>(bearerToken, $"persons?select=id&user_id=eq.{Uri.EscapeDataString(currentUserId)}&limit=1", cancellationToken);

        var familyPayload = new Dictionary<string, object?>
        {
            ["org_id"] = request.Family.OrgId,
            ["primary_contact_id"] = request.Family.PrimaryContactId ?? currentPerson?.Id,
            ["address"] = request.Family.Address.Trim(),
            ["city"] = request.Family.City.Trim(),
            ["province_state"] = request.Family.ProvinceState.Trim(),
            ["postal_zip"] = request.Family.PostalZip.Trim(),
        };

        FamilyRow? familyRow;
        if (!string.IsNullOrWhiteSpace(request.Family.Id))
        {
            familyRow = await MutateSingleAsync<FamilyRow>(HttpMethod.Patch, bearerToken, $"families?id=eq.{Uri.EscapeDataString(request.Family.Id)}", familyPayload, cancellationToken);
        }
        else
        {
            familyRow = await MutateSingleAsync<FamilyRow>(HttpMethod.Post, bearerToken, "families", familyPayload, cancellationToken);
        }

        if (familyRow is null)
        {
            return new FamilyProfileSaveResponseDto { Error = "Unable to save the family record." };
        }

        var savedMembers = new List<FamilyMemberDto>();
        foreach (var member in normalizedMembers)
        {
            var personPayload = new Dictionary<string, object?>
            {
                ["user_id"] = member.UserId ?? (member.Role == "guardian" && !string.IsNullOrWhiteSpace(member.FirstName) && !string.IsNullOrWhiteSpace(member.LastName) ? currentUserId : null),
                ["first_name"] = member.FirstName.Trim(),
                ["last_name"] = member.LastName.Trim(),
                ["email"] = string.IsNullOrWhiteSpace(member.Email) ? null : member.Email.Trim(),
                ["phone"] = string.IsNullOrWhiteSpace(member.Phone) ? null : member.Phone.Trim(),
                ["date_of_birth"] = string.IsNullOrWhiteSpace(member.DateOfBirth) ? null : member.DateOfBirth,
                ["person_type"] = member.PersonType,
            };

            PersonRow? personRow;
            if (!string.IsNullOrWhiteSpace(member.PersonId))
            {
                personRow = await MutateSingleAsync<PersonRow>(HttpMethod.Patch, bearerToken, $"persons?id=eq.{Uri.EscapeDataString(member.PersonId)}", personPayload, cancellationToken);
            }
            else
            {
                personRow = await MutateSingleAsync<PersonRow>(HttpMethod.Post, bearerToken, "persons", personPayload, cancellationToken);
            }

            if (personRow is null)
            {
                return new FamilyProfileSaveResponseDto
                {
                    Family = MapFamily(familyRow),
                    Members = savedMembers,
                    Error = "Unable to save the family member.",
                };
            }

            var membershipPayload = new Dictionary<string, object?>
            {
                ["family_id"] = familyRow.Id,
                ["person_id"] = personRow.Id,
                ["role"] = member.Role,
                ["is_primary_contact"] = member.IsPrimaryContact,
                ["is_emergency_contact"] = member.IsEmergencyContact,
                ["emergency_priority"] = member.IsEmergencyContact ? member.EmergencyPriority ?? 1 : null,
            };

            FamilyMembershipRow? membershipRow;
            if (!string.IsNullOrWhiteSpace(member.Id))
            {
                membershipRow = await MutateSingleAsync<FamilyMembershipRow>(HttpMethod.Patch, bearerToken, $"family_members?id=eq.{Uri.EscapeDataString(member.Id)}", membershipPayload, cancellationToken);
            }
            else
            {
                membershipRow = await MutateSingleAsync<FamilyMembershipRow>(HttpMethod.Post, bearerToken, "family_members", membershipPayload, cancellationToken);
            }

            if (membershipRow is null)
            {
                return new FamilyProfileSaveResponseDto
                {
                    Family = MapFamily(familyRow),
                    Members = savedMembers,
                    Error = "Unable to save the family membership.",
                };
            }

            if (member.IsPrimaryContact)
            {
                await MutateSingleAsync<FamilyRow>(HttpMethod.Patch, bearerToken, $"families?id=eq.{Uri.EscapeDataString(familyRow.Id)}", new Dictionary<string, object?> { ["primary_contact_id"] = personRow.Id }, cancellationToken);
                familyRow = familyRow with { PrimaryContactId = personRow.Id };
            }

            savedMembers.Add(new FamilyMemberDto
            {
                Id = membershipRow.Id,
                PersonId = personRow.Id,
                UserId = personRow.UserId ?? member.UserId,
                FirstName = personRow.FirstName ?? member.FirstName,
                LastName = personRow.LastName ?? member.LastName,
                Email = personRow.Email ?? member.Email,
                Phone = personRow.Phone ?? member.Phone,
                DateOfBirth = personRow.DateOfBirth ?? member.DateOfBirth,
                PersonType = personRow.PersonType ?? member.PersonType,
                Role = membershipRow.Role ?? member.Role,
                IsPrimaryContact = membershipRow.IsPrimaryContact,
                IsEmergencyContact = membershipRow.IsEmergencyContact,
                EmergencyPriority = membershipRow.EmergencyPriority ?? member.EmergencyPriority,
            });
        }

        return new FamilyProfileSaveResponseDto
        {
            Family = MapFamily(familyRow),
            Members = savedMembers,
            Error = null,
        };
    }

    public async Task<string?> RemoveFamilyMemberAsync(string bearerToken, RemoveFamilyMemberRequestDto request, CancellationToken cancellationToken = default)
    {
        var configError = GetSupabaseConfigurationError();
        if (configError is not null)
        {
            return configError;
        }

        if (!string.IsNullOrWhiteSpace(request.MemberId))
        {
            var deleteError = await DeleteAsync(bearerToken, $"family_members?id=eq.{Uri.EscapeDataString(request.MemberId)}", cancellationToken);
            if (deleteError is not null)
            {
                return deleteError;
            }
        }

        if (!string.IsNullOrWhiteSpace(request.PersonId))
        {
            var memberships = await GetListAsync<FamilyMembershipRow>(bearerToken, $"family_members?select=id&person_id=eq.{Uri.EscapeDataString(request.PersonId)}&limit=1", cancellationToken);
            if (memberships.Count == 0)
            {
                var deletePersonError = await DeleteAsync(bearerToken, $"persons?id=eq.{Uri.EscapeDataString(request.PersonId)}", cancellationToken);
                if (deletePersonError is not null)
                {
                    return deletePersonError;
                }
            }
        }

        return null;
    }

    private string? GetSupabaseConfigurationError()
    {
        var url = configuration["Supabase:Url"];
        var anonKey = configuration["Supabase:AnonKey"];

        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(anonKey))
        {
            return "Supabase configuration is missing from the backend settings.";
        }

        return null;
    }

    private async Task<string?> GetCurrentUserIdAsync(string bearerToken, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, BuildSupabaseUri("auth/v1/user"));
        AddHeaders(request, bearerToken);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<SupabaseUserResponse>(stream, JsonOptions, cancellationToken);
        return payload?.Id;
    }

    private async Task<List<T>> GetListAsync<T>(string bearerToken, string pathAndQuery, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, BuildSupabaseUri($"rest/v1/{pathAndQuery}"));
        AddHeaders(request, bearerToken);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var rows = await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions, cancellationToken);
        return rows ?? [];
    }

    private async Task<T?> GetSingleAsync<T>(string bearerToken, string pathAndQuery, CancellationToken cancellationToken)
    {
        var rows = await GetListAsync<T>(bearerToken, pathAndQuery, cancellationToken);
        return rows.Count > 0 ? rows[0] : default;
    }

    private async Task<T?> MutateSingleAsync<T>(HttpMethod method, string bearerToken, string path, object payload, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, BuildSupabaseUri($"rest/v1/{path}"));
        AddHeaders(request, bearerToken);
        request.Headers.TryAddWithoutValidation("Prefer", "return=representation");

        var json = JsonSerializer.Serialize(payload, JsonOptions);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return default;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var rows = await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions, cancellationToken);
        return rows is { Count: > 0 } ? rows[0] : default;
    }

    private async Task<string?> DeleteAsync(string bearerToken, string path, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, BuildSupabaseUri($"rest/v1/{path}"));
        AddHeaders(request, bearerToken);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }

        return null;
    }

    private Uri BuildSupabaseUri(string relativePath)
    {
        var baseUrl = configuration["Supabase:Url"]?.TrimEnd('/');
        return new Uri($"{baseUrl}/{relativePath}", UriKind.Absolute);
    }

    private void AddHeaders(HttpRequestMessage request, string bearerToken)
    {
        var anonKey = configuration["Supabase:AnonKey"] ?? string.Empty;
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        request.Headers.TryAddWithoutValidation("apikey", anonKey);
        request.Headers.TryAddWithoutValidation("Accept", "application/json");
    }

    private static bool HasAnyMemberContent(FamilyMemberDto member)
    {
        return !string.IsNullOrWhiteSpace(member.FirstName)
            || !string.IsNullOrWhiteSpace(member.LastName)
            || !string.IsNullOrWhiteSpace(member.Email)
            || !string.IsNullOrWhiteSpace(member.Phone);
    }

    private static FamilyProfileDto CreateEmptyFamilyProfile(string primaryContactId)
    {
        return new FamilyProfileDto
        {
            PrimaryContactId = primaryContactId,
            OrgId = null,
            Address = string.Empty,
            City = string.Empty,
            ProvinceState = string.Empty,
            PostalZip = string.Empty,
        };
    }

    private static FamilyMemberDto CreatePrimaryMember(PersonRow person)
    {
        return new FamilyMemberDto
        {
            Id = null,
            PersonId = person.Id,
            UserId = person.UserId,
            FirstName = person.FirstName ?? string.Empty,
            LastName = person.LastName ?? string.Empty,
            Email = person.Email ?? string.Empty,
            Phone = person.Phone ?? string.Empty,
            DateOfBirth = person.DateOfBirth,
            PersonType = person.PersonType ?? "adult",
            Role = "guardian",
            IsPrimaryContact = true,
            IsEmergencyContact = false,
            EmergencyPriority = null,
        };
    }

    private static FamilyMemberDto CreateFamilyMember(FamilyMembershipRow membership, IReadOnlyDictionary<string, PersonRow> people)
    {
        people.TryGetValue(membership.PersonId, out var person);

        return new FamilyMemberDto
        {
            Id = membership.Id,
            PersonId = membership.PersonId,
            UserId = person?.UserId,
            FirstName = person?.FirstName ?? string.Empty,
            LastName = person?.LastName ?? string.Empty,
            Email = person?.Email ?? string.Empty,
            Phone = person?.Phone ?? string.Empty,
            DateOfBirth = person?.DateOfBirth,
            PersonType = person?.PersonType ?? "adult",
            Role = membership.Role ?? "guardian",
            IsPrimaryContact = membership.IsPrimaryContact,
            IsEmergencyContact = membership.IsEmergencyContact,
            EmergencyPriority = membership.EmergencyPriority,
        };
    }

    private static FamilyProfileDto MapFamily(FamilyRow family)
    {
        return new FamilyProfileDto
        {
            Id = family.Id,
            OrgId = family.OrgId,
            PrimaryContactId = family.PrimaryContactId,
            Address = family.Address ?? string.Empty,
            City = family.City ?? string.Empty,
            ProvinceState = family.ProvinceState ?? string.Empty,
            PostalZip = family.PostalZip ?? string.Empty,
        };
    }

    private sealed record SupabaseUserResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; init; } = string.Empty;
    }

    private sealed record PersonRow
    {
        [JsonPropertyName("id")]
        public string Id { get; init; } = string.Empty;

        [JsonPropertyName("user_id")]
        public string? UserId { get; init; }

        [JsonPropertyName("first_name")]
        public string? FirstName { get; init; }

        [JsonPropertyName("last_name")]
        public string? LastName { get; init; }

        [JsonPropertyName("email")]
        public string? Email { get; init; }

        [JsonPropertyName("phone")]
        public string? Phone { get; init; }

        [JsonPropertyName("date_of_birth")]
        public string? DateOfBirth { get; init; }

        [JsonPropertyName("person_type")]
        public string? PersonType { get; init; }
    }

    private sealed record FamilyMembershipRow
    {
        [JsonPropertyName("id")]
        public string Id { get; init; } = string.Empty;

        [JsonPropertyName("family_id")]
        public string FamilyId { get; init; } = string.Empty;

        [JsonPropertyName("person_id")]
        public string PersonId { get; init; } = string.Empty;

        [JsonPropertyName("role")]
        public string? Role { get; init; }

        [JsonPropertyName("is_primary_contact")]
        public bool IsPrimaryContact { get; init; }

        [JsonPropertyName("is_emergency_contact")]
        public bool IsEmergencyContact { get; init; }

        [JsonPropertyName("emergency_priority")]
        public int? EmergencyPriority { get; init; }
    }

    private sealed record FamilyRow
    {
        [JsonPropertyName("id")]
        public string Id { get; init; } = string.Empty;

        [JsonPropertyName("org_id")]
        public string? OrgId { get; init; }

        [JsonPropertyName("primary_contact_id")]
        public string? PrimaryContactId { get; init; }

        [JsonPropertyName("address")]
        public string? Address { get; init; }

        [JsonPropertyName("city")]
        public string? City { get; init; }

        [JsonPropertyName("province_state")]
        public string? ProvinceState { get; init; }

        [JsonPropertyName("postal_zip")]
        public string? PostalZip { get; init; }
    }
}