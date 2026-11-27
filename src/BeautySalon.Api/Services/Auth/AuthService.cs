using AutoMapper;
using BeautySalon.Api.Common;
using BeautySalon.Api.Dtos;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;

namespace BeautySalon.Api.Services.Auth;

public interface IAuthService
{
    Task<UserResponseDto> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task<AuthResponseDto> RefreshAsync(RefreshTokenDto dto);
}

public class AuthService(
    IUserRepository users,
    IPasswordHasher hasher,
    ITokenService tokens,
    IMapper mapper,
    TimeProvider clock) : IAuthService
{
    public async Task<UserResponseDto> RegisterAsync(RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await users.GetByEmailAsync(email) is not null)
            throw new BusinessRuleException($"Користувач з email {email} вже зареєстрований");

        var user = new AppUser
        {
            Email = email,
            FullName = dto.FullName,
            PasswordHash = hasher.Hash(dto.Password),
            Role = Roles.User, // самостійна реєстрація — лише роль User
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };
        await users.CreateAsync(user);
        return mapper.Map<UserResponseDto>(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await users.GetByEmailAsync(dto.Email.Trim());
        if (user is null || !hasher.Verify(dto.Password, user.PasswordHash))
            throw new AuthException("Невірний email або пароль");

        return await IssueTokensAsync(user);
    }

    public async Task<AuthResponseDto> RefreshAsync(RefreshTokenDto dto)
    {
        var user = await users.GetByRefreshTokenAsync(dto.RefreshToken)
                   ?? throw new AuthException("Refresh token недійсний");

        if (user.RefreshTokenExpiresAt is null || user.RefreshTokenExpiresAt <= clock.GetUtcNow().UtcDateTime)
            throw new AuthException("Строк дії refresh token минув, увійдіть повторно");

        // Ротація: старий refresh token замінюється новим і більше не може бути використаний
        return await IssueTokensAsync(user);
    }

    private async Task<AuthResponseDto> IssueTokensAsync(AppUser user)
    {
        var (access, accessExp) = tokens.CreateAccessToken(user);
        var (refresh, refreshExp) = tokens.CreateRefreshToken();

        user.RefreshToken = refresh;
        user.RefreshTokenExpiresAt = refreshExp;
        await users.UpdateAsync(user);

        return new AuthResponseDto
        {
            AccessToken = access,
            AccessTokenExpiresAt = accessExp,
            RefreshToken = refresh,
            RefreshTokenExpiresAt = refreshExp,
            Email = user.Email,
            Role = user.Role
        };
    }
}
