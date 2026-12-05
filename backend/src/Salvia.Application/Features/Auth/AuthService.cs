using Salvia.Application.Abstractions;
using Salvia.Domain.Auth;
using Salvia.Domain.Common;

namespace Salvia.Application.Features.Auth;

public interface IAuthService
{
    Task<Result<AuthTokensResult>> LoginAsync(LoginCommand command, CancellationToken ct);
    Task<Result<AuthTokensResult>> RefreshAsync(string? rawRefreshToken, CancellationToken ct);
    Task<Result> LogoutAsync(string? rawRefreshToken, CancellationToken ct);
    Task<Result<CurrentUserResponse>> GetCurrentUserAsync(Guid userId, CancellationToken ct);
}

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<Result<AuthTokensResult>> LoginAsync(LoginCommand command, CancellationToken ct)
    {
        string normalizedEmail = User.NormalizeEmail(command.Email);
        User? user = await _userRepository.GetByEmailAsync(normalizedEmail, ct);

        if (user is null || !_passwordHasher.Verify(command.Password, user.PasswordHash))
        {
            return Result.Failure<AuthTokensResult>(AuthErrors.InvalidCredentials);
        }

        return await IssueTokensAsync(user, ct);
    }

    public async Task<Result<AuthTokensResult>> RefreshAsync(string? rawRefreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return Result.Failure<AuthTokensResult>(AuthErrors.InvalidRefreshToken);
        }

        string tokenHash = _tokenService.HashRefreshToken(rawRefreshToken);
        RefreshToken? existingToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, ct);
        DateTimeOffset now = _clock.UtcNow;

        if (existingToken is null || !existingToken.IsActive(now))
        {
            return Result.Failure<AuthTokensResult>(AuthErrors.InvalidRefreshToken);
        }

        User? user = await _userRepository.GetByIdAsync(existingToken.UserId, ct);
        if (user is null)
        {
            return Result.Failure<AuthTokensResult>(AuthErrors.InvalidRefreshToken);
        }

        existingToken.Revoke(now);
        return await IssueTokensAsync(user, ct);
    }

    public async Task<Result> LogoutAsync(string? rawRefreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return Result.Success();
        }

        string tokenHash = _tokenService.HashRefreshToken(rawRefreshToken);
        RefreshToken? existingToken = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, ct);

        if (existingToken is not null && existingToken.RevokedAt is null)
        {
            existingToken.Revoke(_clock.UtcNow);
            await _unitOfWork.SaveChangesAsync(ct);
        }

        return Result.Success();
    }

    public async Task<Result<CurrentUserResponse>> GetCurrentUserAsync(Guid userId, CancellationToken ct)
    {
        User? user = await _userRepository.GetByIdAsync(userId, ct);
        if (user is null)
        {
            return Result.Failure<CurrentUserResponse>(AuthErrors.UserNotFound);
        }

        return Result.Success(new CurrentUserResponse(user.Id, user.Email));
    }

    private async Task<Result<AuthTokensResult>> IssueTokensAsync(User user, CancellationToken ct)
    {
        DateTimeOffset now = _clock.UtcNow;
        DateTimeOffset expiresAt = now.Add(_tokenService.RefreshTokenLifetime);

        string accessToken = _tokenService.GenerateAccessToken(user);
        string rawRefreshToken = _tokenService.GenerateRefreshToken();
        string refreshTokenHash = _tokenService.HashRefreshToken(rawRefreshToken);

        Result<RefreshToken> refreshTokenResult = RefreshToken.Create(user.Id, refreshTokenHash, expiresAt, now);
        if (refreshTokenResult.IsFailure)
        {
            return Result.Failure<AuthTokensResult>(refreshTokenResult.Error);
        }

        await _refreshTokenRepository.AddAsync(refreshTokenResult.Value, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new AuthTokensResult(accessToken, rawRefreshToken, expiresAt));
    }
}
