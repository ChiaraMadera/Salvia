using FluentAssertions;
using Salvia.Application.Abstractions;
using Salvia.Application.Features.Auth;
using Salvia.Domain.Auth;
using Salvia.Domain.Common;

namespace Salvia.Application.UnitTests.Features.Auth;

public sealed class AuthServiceTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 5, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsTokensAndPersistsHashedRefreshToken()
    {
        User user = User.Create("owner@salvia.local", "hash:Secret123!", FixedNow).Value;
        FakeAuthContext ctx = new(FixedNow, user);

        Result<AuthTokensResult> result = await ctx.Service.LoginAsync(
            new LoginCommand("OWNER@salvia.local", "Secret123!"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.AccessToken.Should().Be($"jwt:{user.Id}");
        result.Value.RefreshToken.Should().Be("raw-refresh-1");
        ctx.RefreshTokens.StoredTokens.Should().ContainSingle(token =>
            token.UserId == user.Id
            && token.TokenHash == "sha256:raw-refresh-1"
            && token.IsActive(FixedNow));
        ctx.UnitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmailOrWrongPassword_ReturnsSameGenericUnauthorizedError()
    {
        User user = User.Create("owner@salvia.local", "hash:Secret123!", FixedNow).Value;
        FakeAuthContext ctx = new(FixedNow, user);

        Result<AuthTokensResult> unknownEmail = await ctx.Service.LoginAsync(
            new LoginCommand("other@salvia.local", "Secret123!"),
            CancellationToken.None);
        Result<AuthTokensResult> wrongPassword = await ctx.Service.LoginAsync(
            new LoginCommand("owner@salvia.local", "WrongPassword!"),
            CancellationToken.None);

        unknownEmail.IsFailure.Should().BeTrue();
        wrongPassword.IsFailure.Should().BeTrue();
        unknownEmail.Error.Should().Be(wrongPassword.Error);
        unknownEmail.Error.Type.Should().Be(ErrorType.Unauthorized);
    }

    [Fact]
    public async Task RefreshAsync_WithActiveToken_RotatesRefreshTokenAndIssuesNewAccessToken()
    {
        User user = User.Create("owner@salvia.local", "hash:Secret123!", FixedNow).Value;
        FakeAuthContext ctx = new(FixedNow, user);

        Result<AuthTokensResult> login = await ctx.Service.LoginAsync(
            new LoginCommand("owner@salvia.local", "Secret123!"),
            CancellationToken.None);

        Result<AuthTokensResult> refreshed = await ctx.Service.RefreshAsync(
            login.Value.RefreshToken,
            CancellationToken.None);

        refreshed.IsSuccess.Should().BeTrue();
        refreshed.Value.RefreshToken.Should().Be("raw-refresh-2");
        ctx.RefreshTokens.StoredTokens.Should().HaveCount(2);
        ctx.RefreshTokens.StoredTokens[0].RevokedAt.Should().Be(FixedNow);
        ctx.RefreshTokens.StoredTokens[1].IsActive(FixedNow).Should().BeTrue();
    }

    [Fact]
    public async Task RefreshAsync_AfterLogout_ReturnsUnauthorizedFailure()
    {
        User user = User.Create("owner@salvia.local", "hash:Secret123!", FixedNow).Value;
        FakeAuthContext ctx = new(FixedNow, user);

        Result<AuthTokensResult> login = await ctx.Service.LoginAsync(
            new LoginCommand("owner@salvia.local", "Secret123!"),
            CancellationToken.None);

        await ctx.Service.LogoutAsync(login.Value.RefreshToken, CancellationToken.None);

        Result<AuthTokensResult> refreshAfterLogout = await ctx.Service.RefreshAsync(
            login.Value.RefreshToken,
            CancellationToken.None);

        refreshAfterLogout.IsFailure.Should().BeTrue();
        refreshAfterLogout.Error.Type.Should().Be(ErrorType.Unauthorized);
    }

    private sealed class FakeAuthContext
    {
        public FakeUserRepository Users { get; }
        public FakeRefreshTokenRepository RefreshTokens { get; }
        public FakeUnitOfWork UnitOfWork { get; }
        public AuthService Service { get; }

        public FakeAuthContext(DateTimeOffset now, params User[] users)
        {
            Users = new FakeUserRepository(users);
            RefreshTokens = new FakeRefreshTokenRepository();
            UnitOfWork = new FakeUnitOfWork();
            Service = new AuthService(
                Users,
                RefreshTokens,
                new FakePasswordHasher(),
                new FakeTokenService(),
                UnitOfWork,
                new FakeClock(now));
        }
    }

    private sealed class FakeUserRepository(params User[] users) : IUserRepository
    {
        private readonly List<User> _users = [.. users];

        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct) =>
            Task.FromResult(_users.FirstOrDefault(u => u.Email == normalizedEmail));

        public Task<User?> GetByIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(_users.FirstOrDefault(u => u.Id == id));

        public Task AddAsync(User user, CancellationToken ct)
        {
            _users.Add(user);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
    {
        public List<RefreshToken> StoredTokens { get; } = [];

        public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken ct) =>
            Task.FromResult(StoredTokens.FirstOrDefault(t => t.TokenHash == tokenHash));

        public Task AddAsync(RefreshToken refreshToken, CancellationToken ct)
        {
            StoredTokens.Add(refreshToken);
            return Task.CompletedTask;
        }
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => $"hash:{password}";
        public bool Verify(string password, string passwordHash) => passwordHash == $"hash:{password}";
    }

    private sealed class FakeTokenService : ITokenService
    {
        private int _counter;

        public string GenerateAccessToken(User user) => $"jwt:{user.Id}";
        public string GenerateRefreshToken() => $"raw-refresh-{++_counter}";
        public string HashRefreshToken(string rawToken) => $"sha256:{rawToken}";
        public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(30);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken ct)
        {
            SaveCount++;
            return Task.FromResult(1);
        }
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
