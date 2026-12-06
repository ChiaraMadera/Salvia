using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Salvia.Api.IntegrationTests.Infrastructure;

namespace Salvia.Api.IntegrationTests.Profile;

public sealed class ProfileEndpointsTests : IClassFixture<SalviaWebApplicationFactory>
{
    private readonly SalviaWebApplicationFactory _factory;

    public ProfileEndpointsTests(SalviaWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetProfile_WithoutToken_Returns401ProblemDetails()
    {
        using HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/profile");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task PutAndGetProfile_CreatesAndUpdatesSingleMedicalProfile()
    {
        using HttpClient client = await CreateAuthenticatedClientAsync();

        // 1. Initial GET before creation returns empty profile shell
        HttpResponseMessage initialGet = await client.GetAsync("/api/profile");
        initialGet.StatusCode.Should().Be(HttpStatusCode.OK);
        ProfileDto? emptyProfile = await initialGet.Content.ReadFromJsonAsync<ProfileDto>();
        emptyProfile.Should().NotBeNull();
        emptyProfile!.InsuranceName.Should().BeNull();

        // 2. First PUT creates profile
        HttpResponseMessage createResponse = await client.PutAsJsonAsync("/api/profile", new
        {
            insuranceName = "OSDE",
            insurancePlan = "310",
            insuranceMemberId = "6080123456",
            insurancePhone = "0810-888-7788",
            primaryDoctorName = "Dra. García",
            primaryDoctorSpecialty = "Endocrinología",
            primaryDoctorContact = "Consultorio Central",
            diagnosis = "HSC perdedora de sal",
            emergencyNotes = "Aplicar hidrocortisona ante fiebre o vómitos",
        });

        createResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        ProfileDto? created = await createResponse.Content.ReadFromJsonAsync<ProfileDto>();
        created!.InsuranceName.Should().Be("OSDE");
        created.Diagnosis.Should().Be("HSC perdedora de sal");
        created.UpdatedAt.Should().NotBeNull();

        // 3. Second PUT updates existing profile
        HttpResponseMessage updateResponse = await client.PutAsJsonAsync("/api/profile", new
        {
            insuranceName = "OSDE",
            insurancePlan = "410",
            insuranceMemberId = "6080123456",
            insurancePhone = "0810-888-7788",
            primaryDoctorName = "Dra. García",
            primaryDoctorSpecialty = "Endocrinología",
            primaryDoctorContact = "Nuevo teléfono 11-5555-0000",
            diagnosis = "HSC perdedora de sal",
            emergencyNotes = "Dosis de estrés indicada por endocrinóloga",
        });

        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // 4. Subsequent GET reflects updated data
        HttpResponseMessage finalGet = await client.GetAsync("/api/profile");
        finalGet.StatusCode.Should().Be(HttpStatusCode.OK);
        ProfileDto? updated = await finalGet.Content.ReadFromJsonAsync<ProfileDto>();
        updated!.InsurancePlan.Should().Be("410");
        updated.PrimaryDoctorContact.Should().Be("Nuevo teléfono 11-5555-0000");
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        HttpClient client = _factory.CreateClient();
        HttpResponseMessage login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = SalviaWebApplicationFactory.SeedEmail,
            password = SalviaWebApplicationFactory.SeedPassword,
        });
        login.EnsureSuccessStatusCode();
        LoginResponse? payload = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload!.AccessToken);
        return client;
    }

    private sealed record LoginResponse(string AccessToken);

    private sealed record ProfileDto(
        string? InsuranceName,
        string? InsurancePlan,
        string? InsuranceMemberId,
        string? InsurancePhone,
        string? PrimaryDoctorName,
        string? PrimaryDoctorSpecialty,
        string? PrimaryDoctorContact,
        string? Diagnosis,
        string? EmergencyNotes,
        DateTimeOffset? UpdatedAt);
}
