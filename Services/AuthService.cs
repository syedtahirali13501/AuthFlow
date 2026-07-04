using AuthFlow.API.Dto;
using AuthFlow.API.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthFlow.API.Services
{

    public interface IAuthService
    {
        Task<(bool Success, string Error)> RegisterAsync(RegisterUserRequest request);
        Task<(bool Success, string Error, AuthResponseDto? Response)> LoginAsync(LoginRequestDto request);
        Task<(bool Success, string Error, AuthResponseDto? Response)> RefreshAsync(string refreshToken);
        Task LogoutAsync(string refreshToken);
    }


    public class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly ITokenService _tokenService;

        public AuthService(AppDbContext db, ITokenService tokenService)
        {
            _db = db;
            _tokenService = tokenService;
        }

        public async Task<(bool Success, string Error)> RegisterAsync(RegisterUserRequest request)
        {
            var existing = await _db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (existing is not null)
                return (false, "Email already registered");

            var user = new User
            {
                FullName = request.FullName,
                Email = request.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            return (true, string.Empty);
        }

        public async Task<(bool Success, string Error, AuthResponseDto? Response)> LoginAsync(LoginRequestDto request)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return (false, "Invalid email or password", null);

            var accessToken = _tokenService.GenerateAccessToken(user);
            var refreshToken = _tokenService.GenerateRefreshToken();

            _db.RefreshTokens.Add(new RefreshToken
            {
                Token = refreshToken,
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(7)
            });

            await _db.SaveChangesAsync();

            return (true, string.Empty, new AuthResponseDto
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken
            });
        }

        public async Task<(bool Success, string Error, AuthResponseDto? Response)> RefreshAsync(string refreshToken)
        {
            var storedToken = await _db.RefreshTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Token == refreshToken);

            if (storedToken is null || !storedToken.IsActive || storedToken.User is null)
                return (false, "Invalid or expired refresh token", null);

            storedToken.IsRevoked = true;

            var newAccessToken = _tokenService.GenerateAccessToken(storedToken.User);
            var newRefreshToken = _tokenService.GenerateRefreshToken();

            _db.RefreshTokens.Add(new RefreshToken
            {
                Token = newRefreshToken,
                UserId = storedToken.UserId,
                ExpiresAt = DateTime.UtcNow.AddDays(7)
            });

            await _db.SaveChangesAsync();

            return (true, string.Empty, new AuthResponseDto
            {
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken
            });
        }

        public async Task LogoutAsync(string refreshToken)
        {
            var storedToken = await _db.RefreshTokens
                .FirstOrDefaultAsync(t => t.Token == refreshToken);

            if (storedToken is not null)
            {
                storedToken.IsRevoked = true;
                await _db.SaveChangesAsync();
            }
        }
    }
}
