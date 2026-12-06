using FluentAssertions;
using Salvia.Domain.Common;
using Salvia.Domain.Studies;

namespace Salvia.Domain.UnitTests.Studies;

public sealed class FileMetadataTests
{
    [Theory]
    [InlineData("lab-results.pdf", "application/pdf", 1024)]
    [InlineData("scan.jpg", "image/jpeg", 2048)]
    [InlineData("scan.jpeg", "image/jpeg", 2048)]
    [InlineData("scan.png", "image/png", 4096)]
    [InlineData("scan.webp", "image/webp", 26_214_400)]
    public void Create_WithAllowedTypeAndSize_Succeeds(string fileName, string contentType, long sizeBytes)
    {
        Result<FileMetadata> result = FileMetadata.Create(fileName, contentType, sizeBytes);

        result.IsSuccess.Should().BeTrue();
        result.Value.FileName.Should().Be(fileName);
        result.Value.ContentType.Should().Be(contentType);
        result.Value.SizeBytes.Should().Be(sizeBytes);
    }

    [Theory]
    [InlineData("malware.exe", "application/x-msdownload")]
    [InlineData("malware.exe", "application/pdf")]
    [InlineData("script.html", "text/html")]
    [InlineData("archive.zip", "application/zip")]
    public void Create_WithDisallowedFileOrMimeMismatch_ReturnsValidationFailure(string fileName, string contentType)
    {
        Result<FileMetadata> result = FileMetadata.Create(fileName, contentType, 1024);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(26_214_401)]
    public void Create_WithInvalidSize_ReturnsValidationFailure(long invalidSize)
    {
        Result<FileMetadata> result = FileMetadata.Create("report.pdf", "application/pdf", invalidSize);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("FileMetadata.InvalidSize");
    }

    [Theory]
    [InlineData("report\r\nX-Injected: 1.pdf")]
    [InlineData("bad\0name.pdf")]
    public void Create_WithControlCharactersInName_ReturnsValidationFailure(string invalidName)
    {
        Result<FileMetadata> result = FileMetadata.Create(invalidName, "application/pdf", 1024);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("FileMetadata.InvalidName");
    }
}
