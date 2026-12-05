using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using Salvia.Application.Abstractions;

namespace Salvia.Infrastructure.Security;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public sealed class Argon2PasswordHasher : IPasswordHasher
{
    private const int SaltSizeBytes = 16;
    private const int HashSizeBytes = 32;
    private const int MemorySizeKb = 65_536;
    private const int Iterations = 3;
    private const int DegreeOfParallelism = 1;

    public string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        byte[] hash = ComputeHash(password, salt, MemorySizeKb, Iterations, DegreeOfParallelism);

        return $"$argon2id$v=19$m={MemorySizeKb},t={Iterations},p={DegreeOfParallelism}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(passwordHash))
        {
            return false;
        }

        string[] parts = passwordHash.Split('$', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5 || parts[0] != "argon2id")
        {
            return false;
        }

        if (!TryParseParameters(parts[2], out int memoryKb, out int iterations, out int parallelism))
        {
            return false;
        }

        byte[] salt;
        byte[] expectedHash;
        try
        {
            salt = Convert.FromBase64String(parts[3]);
            expectedHash = Convert.FromBase64String(parts[4]);
        }
        catch (FormatException)
        {
            return false;
        }

        byte[] actualHash = ComputeHash(password, salt, memoryKb, iterations, parallelism);
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    private static byte[] ComputeHash(
        string password,
        byte[] salt,
        int memoryKb,
        int iterations,
        int parallelism)
    {
        using Argon2id argon2 = new(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = memoryKb,
            Iterations = iterations,
            DegreeOfParallelism = parallelism,
        };

        return argon2.GetBytes(HashSizeBytes);
    }

    private static bool TryParseParameters(
        string paramSection,
        out int memoryKb,
        out int iterations,
        out int parallelism)
    {
        memoryKb = 0;
        iterations = 0;
        parallelism = 0;

        string[] tokens = paramSection.Split(',');
        foreach (string token in tokens)
        {
            string[] pair = token.Split('=');
            if (pair.Length != 2 || !int.TryParse(pair[1], out int value))
            {
                return false;
            }

            switch (pair[0])
            {
                case "m":
                    memoryKb = value;
                    break;
                case "t":
                    iterations = value;
                    break;
                case "p":
                    parallelism = value;
                    break;
            }
        }

        return memoryKb > 0 && iterations > 0 && parallelism > 0;
    }
}
