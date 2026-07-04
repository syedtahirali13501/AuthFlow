using AuthFlow.API.Services;
using Microsoft.AspNetCore.Mvc;
using AuthFlow.API.Dto;

namespace AuthFlow.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterUserRequest request)
        {
            var (success, error) = await _authService.RegisterAsync(request);
            if (!success) return BadRequest(new { message = error });
            return Ok(new { message = "Registered successfully" });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequestDto request)
        {
            var (success, error, response) = await _authService.LoginAsync(request);
            if (!success) return Unauthorized(new { message = error });
            return Ok(response);
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(RefreshRequestDto request)
        {
            var (success, error, response) = await _authService.RefreshAsync(request.RefreshToken);
            if (!success) return Unauthorized(new { message = error });
            return Ok(response);
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout(RefreshRequestDto request)
        {
            await _authService.LogoutAsync(request.RefreshToken);
            return NoContent();
        }
    }
}