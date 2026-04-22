using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using StudentHubApi.Models;
using StudentHubApi.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace StudentHubApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly MongoService _mongoService;
        private readonly IConfiguration _configuration;
        public AuthController(MongoService mongoService, IConfiguration configuration)
        {
            _mongoService = mongoService;
            _configuration = configuration;
        }
        [HttpGet("login")]
        public async Task Login()
        {
            await HttpContext.ChallengeAsync("GitHub", new AuthenticationProperties
            {
                RedirectUri = "/api/Auth/callback"
            });
        }
        [HttpGet("callback")]
        public async Task<IActionResult> Callback()
        {
            var refreshToken = GenerateRefreshToken();
            var result = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            if (!result.Succeeded || result.Principal == null)
                return Unauthorized();

            var userClaims = result.Principal;


            var githubId = userClaims.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var email = userClaims.FindFirst(ClaimTypes.Email)?.Value;
            var name = userClaims.Identity?.Name;


            var existingUser = await _mongoService.GetByGithubId(githubId);
            if (existingUser == null)
            {
                existingUser = new AppUser
                {
                    GithubId = githubId,
                    Email = email,
                    Name = name
                };
                await _mongoService.Create(existingUser);
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                claims: new[]
                {
            new Claim("id", existingUser.Id.ToString()),
            new Claim(ClaimTypes.Email, existingUser.Email ?? "")
                },
                expires: DateTime.Now.AddHours(1),
                signingCredentials: creds
            );

            var jwt = new JwtSecurityTokenHandler().WriteToken(token);

            existingUser.RefreshToken = refreshToken;
            existingUser.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);

            await _mongoService.Update(existingUser);
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            return Ok(new
            {
                user = existingUser,
                token = jwt,
                refreshToken= refreshToken
            });
        }
        [HttpGet("profile")]
        [Authorize]
        public IActionResult Profile()
        {

            var userId = User.FindFirst("id")?.Value;
            var email = User.FindFirst(ClaimTypes.Email)?.Value;
            return Ok(new
            {
                userId,
                email
            });
        }
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] string refreshToken)
        {
            var user = await _mongoService.GetByRefreshToken(refreshToken);

            if (user == null || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
                return Unauthorized();

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                claims: new[]
                {
            new Claim("id", user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email ?? "")
                },
                expires: DateTime.Now.AddMinutes(15),
                signingCredentials: creds
            );

            var newJwt = new JwtSecurityTokenHandler().WriteToken(token);

            // ROTATION
            var newRefreshToken = GenerateRefreshToken();

            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);

            await _mongoService.Update(user);

            return Ok(new
            {
                token = newJwt,
                refreshToken = newRefreshToken
            });
        }
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] string refreshToken)
{
    var user = await _mongoService.GetByRefreshToken(refreshToken);

    if (user == null)
        return Ok();

    user.RefreshToken = null;
    user.RefreshTokenExpiryTime = DateTime.MinValue;

    await _mongoService.Update(user);

    return Ok("Logged out");
}
        
        private string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomNumber);
                return Convert.ToBase64String(randomNumber);
            }
        }

    }
}
