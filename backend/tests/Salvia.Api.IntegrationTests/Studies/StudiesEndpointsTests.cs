using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Salvia.Api.IntegrationTests.Infrastructure;

namespace Salvia.Api.IntegrationTests.Studies;

public sealed class StudiesEndpointsTests : IClassFixture<SalviaWebApplicationFactory>
{
    private readonly SalviaWebApplicationFactory _factory;

    public StudiesEndpointsTests(SalviaWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task TC01_GetStudies_WithoutToken_Returns401ProblemDetails()
    {
        using HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/studies");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Categories_AreSeededByDefault_AndSupportCustomCategoryCreation()
    {
        using HttpClient client = await CreateAuthenticatedClientAsync();

        List<CategoryDto>? seeded = await client.GetFromJsonAsync<List<CategoryDto>>("/api/study-categories");
        seeded.Should().NotBeNull();
        seeded!.Select(c => c.Slug).Should().Contain(["bloodwork", "ultrasound", "urine", "other"]);

        HttpResponseMessage created = await client.PostAsJsonAsync("/api/study-categories", new
        {
            name = "Resonancia Magnética",
        });

        created.StatusCode.Should().Be(HttpStatusCode.Created);
        CategoryDto? custom = await created.Content.ReadFromJsonAsync<CategoryDto>();
        custom!.Slug.Should().Be("resonancia-magnetica");
    }

    [Fact]
    public async Task TC03_RequestUploadUrl_WithExeOrOversizedFile_Returns400AndStoresNothing()
    {
        using HttpClient client = await CreateAuthenticatedClientAsync();
        Guid categoryId = await GetCategoryIdBySlugAsync(client, "bloodwork");
        StudyDetailDto study = await CreateStudyAsync(client, categoryId, "2026-11-01", "Lab TC03", ["tc03"]);

        int initialUploadCalls = _factory.FakeStorage.RequestedUploadKeys.Count;

        HttpResponseMessage exeResponse = await client.PostAsJsonAsync($"/api/studies/{study.Id}/files/upload-url", new
        {
            fileName = "malicious.exe",
            contentType = "application/x-msdownload",
            sizeBytes = 1024,
        });
        exeResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        HttpResponseMessage hugeResponse = await client.PostAsJsonAsync($"/api/studies/{study.Id}/files/upload-url", new
        {
            fileName = "huge.pdf",
            contentType = "application/pdf",
            sizeBytes = 26_214_401,
        });
        hugeResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        _factory.FakeStorage.RequestedUploadKeys.Count.Should().Be(initialUploadCalls);

        StudyDetailDto? detail = await client.GetFromJsonAsync<StudyDetailDto>($"/api/studies/{study.Id}");
        detail!.Files.Should().BeEmpty();
    }

    [Fact]
    public async Task TC04_CreateStudy_AttachTwoPdfs_GetDetailAndDownloadUrlWithTtlAtMost300s()
    {
        using HttpClient client = await CreateAuthenticatedClientAsync();
        Guid categoryId = await GetCategoryIdBySlugAsync(client, "bloodwork");
        StudyDetailDto study = await CreateStudyAsync(client, categoryId, "2026-11-15", "Perfil completo", ["17-ohp"]);

        StudyFileDto file1 = await AttachFileAsync(client, study.Id, "parte-1.pdf", "application/pdf", 120_000);
        StudyFileDto file2 = await AttachFileAsync(client, study.Id, "parte-2.pdf", "application/pdf", 240_000);

        StudyDetailDto? detail = await client.GetFromJsonAsync<StudyDetailDto>($"/api/studies/{study.Id}");
        detail!.Files.Should().HaveCount(2);
        detail.Files.Select(f => f.Id).Should().Contain([file1.Id, file2.Id]);

        DownloadUrlDto? download = await client.GetFromJsonAsync<DownloadUrlDto>(
            $"/api/studies/{study.Id}/files/{file1.Id}/download-url");
        download.Should().NotBeNull();
        download!.DownloadUrl.Should().StartWith("https://r2.test/download/");
        download.ExpiresInSeconds.Should().BeInRange(1, 300);

        // Delete study removes objects from R2
        HttpResponseMessage deleteResponse = await client.DeleteAsync($"/api/studies/{study.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        _factory.FakeStorage.DeletedKeys.Should().HaveCountGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task TC05_FilterStudies_ByCategoryAndTagSearch_ReturnsMatchingOrderedByDateDesc()
    {
        using HttpClient client = await CreateAuthenticatedClientAsync();
        Guid bloodworkId = await GetCategoryIdBySlugAsync(client, "bloodwork");
        Guid ultrasoundId = await GetCategoryIdBySlugAsync(client, "ultrasound");

        StudyDetailDto olderMatch = await CreateStudyAsync(client, bloodworkId, "2026-06-10", "Control Junio", ["tc05-cortisol"]);
        StudyDetailDto newerMatch = await CreateStudyAsync(client, bloodworkId, "2026-10-20", "Control Octubre", ["tc05-cortisol", "renina"]);
        await CreateStudyAsync(client, ultrasoundId, "2026-11-01", "Eco Abdominal", ["tc05-cortisol"]);

        List<StudySummaryDto>? filtered = await client.GetFromJsonAsync<List<StudySummaryDto>>(
            $"/api/studies?categoryId={bloodworkId}&search=tc05-cortisol");

        filtered.Should().NotBeNull();
        filtered!.Select(s => s.Id).Should().Equal(newerMatch.Id, olderMatch.Id);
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

    private static async Task<Guid> GetCategoryIdBySlugAsync(HttpClient client, string slug)
    {
        List<CategoryDto>? categories = await client.GetFromJsonAsync<List<CategoryDto>>("/api/study-categories");
        return categories!.Single(c => c.Slug == slug).Id;
    }

    private static async Task<StudyDetailDto> CreateStudyAsync(
        HttpClient client,
        Guid categoryId,
        string date,
        string title,
        string[] tags)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/studies", new
        {
            categoryId,
            studyDate = date,
            title,
            notes = "Notas de prueba",
            tags,
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<StudyDetailDto>())!;
    }

    private static async Task<StudyFileDto> AttachFileAsync(
        HttpClient client,
        Guid studyId,
        string fileName,
        string contentType,
        long sizeBytes)
    {
        HttpResponseMessage urlResp = await client.PostAsJsonAsync($"/api/studies/{studyId}/files/upload-url", new
        {
            fileName,
            contentType,
            sizeBytes,
        });
        urlResp.StatusCode.Should().Be(HttpStatusCode.OK);
        UploadUrlDto? upload = await urlResp.Content.ReadFromJsonAsync<UploadUrlDto>();

        HttpResponseMessage confirmResp = await client.PostAsJsonAsync($"/api/studies/{studyId}/files/confirm", new
        {
            storageKey = upload!.StorageKey,
            fileName,
            contentType,
            sizeBytes,
        });
        confirmResp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await confirmResp.Content.ReadFromJsonAsync<StudyFileDto>())!;
    }

    private sealed record LoginResponse(string AccessToken);
    private sealed record CategoryDto(Guid Id, string Name, string Slug);
    private sealed record UploadUrlDto(string UploadUrl, string StorageKey, int ExpiresInSeconds);
    private sealed record DownloadUrlDto(string DownloadUrl, int ExpiresInSeconds);
    private sealed record StudyFileDto(Guid Id, string FileName, string ContentType, long SizeBytes, DateTimeOffset UploadedAt);
    private sealed record StudySummaryDto(Guid Id, Guid CategoryId, DateOnly StudyDate, string Title, int FileCount);
    private sealed record StudyDetailDto(Guid Id, Guid CategoryId, DateOnly StudyDate, string Title, List<StudyFileDto> Files);
}
