using Salvia.Domain.Common;

namespace Salvia.Domain.Studies;

public sealed record FileMetadata
{
    public const long MaxSizeBytes = 26_214_400; // 25 MB

    private static readonly Dictionary<string, string[]> AllowedExtensionsByMime = new(StringComparer.OrdinalIgnoreCase)
    {
        ["application/pdf"] = [".pdf"],
        ["image/jpeg"] = [".jpg", ".jpeg"],
        ["image/png"] = [".png"],
        ["image/webp"] = [".webp"],
    };

    private FileMetadata(string fileName, string contentType, long sizeBytes)
    {
        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
    }

    public string FileName { get; }
    public string ContentType { get; }
    public long SizeBytes { get; }

    public static Result<FileMetadata> Create(string fileName, string contentType, long sizeBytes)
    {
        string trimmedName = (fileName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmedName)
            || trimmedName.Length > 255
            || trimmedName.Any(char.IsControl))
        {
            return Result.Failure<FileMetadata>(DomainError.Validation(
                "FileMetadata.InvalidName",
                "A valid file name (1-255 printable characters) is required."));
        }

        string safeName = Path.GetFileName(trimmedName);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            return Result.Failure<FileMetadata>(DomainError.Validation(
                "FileMetadata.InvalidName",
                "File name is invalid."));
        }

        if (sizeBytes <= 0 || sizeBytes > MaxSizeBytes)
        {
            return Result.Failure<FileMetadata>(DomainError.Validation(
                "FileMetadata.InvalidSize",
                "File size must be greater than 0 and at most 25 MB."));
        }

        string normalizedMime = (contentType ?? string.Empty).Trim().ToLowerInvariant();
        if (!AllowedExtensionsByMime.TryGetValue(normalizedMime, out string[]? allowedExtensions))
        {
            return Result.Failure<FileMetadata>(DomainError.Validation(
                "FileMetadata.DisallowedType",
                "Only PDF, JPEG, PNG, and WebP files are allowed."));
        }

        string extension = Path.GetExtension(safeName);
        if (!allowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return Result.Failure<FileMetadata>(DomainError.Validation(
                "FileMetadata.DisallowedType",
                "File extension does not match an allowed content type."));
        }

        return Result.Success(new FileMetadata(safeName, normalizedMime, sizeBytes));
    }
}
