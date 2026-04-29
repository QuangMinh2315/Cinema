using BaseCore.Common;
using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace BaseCore.APIService.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly MySqlDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthController(MySqlDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            {
                return BadRequest(new { message = "Full name, email and password are required" });
            }

            if (await _context.CinemaUsers.AnyAsync(x => x.Email == dto.Email))
            {
                return BadRequest(new { message = "Email already exists" });
            }

            var user = new CinemaUser
            {
                FullName = dto.FullName,
                Email = dto.Email,
                Phone = dto.Phone,
                PasswordHash = TokenHelper.HashPasswordForStorage(dto.Password),
                DateOfBirth = dto.DateOfBirth,
                Gender = dto.Gender,
                RoleId = dto.RoleId ?? 1,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.CinemaUsers.Add(user);
            await _context.SaveChangesAsync();

            var roleName = await ResolveRoleName(user.RoleId);
            var token = GenerateJwtToken(user, roleName);

            return Ok(new
            {
                token,
                role = roleName,
                user = new
                {
                    user.UserId,
                    user.RoleId,
                    user.FullName,
                    user.Email,
                    user.Phone,
                    user.AvatarUrl,
                    user.DateOfBirth,
                    user.Gender,
                    user.IsActive
                }
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            {
                return BadRequest(new { message = "Email and password are required" });
            }

            var user = await _context.CinemaUsers.FirstOrDefaultAsync(x => x.Email == dto.Email && x.IsActive);
            if (user == null || !TokenHelper.IsValidStoredPassword(dto.Password, user.PasswordHash))
            {
                return Unauthorized(new { message = "Invalid email or password" });
            }

            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            var roleName = await ResolveRoleName(user.RoleId);
            var token = GenerateJwtToken(user, roleName);

            return Ok(new
            {
                token,
                role = roleName,
                user = new
                {
                    user.UserId,
                    user.RoleId,
                    user.FullName,
                    user.Email,
                    user.Phone,
                    user.AvatarUrl,
                    user.DateOfBirth,
                    user.Gender,
                    user.IsActive
                }
            });
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetProfile()
        {
            var authHeader = Request.Headers["Authorization"].ToString();
            if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
            {
                return Unauthorized(new { message = "Invalid token" });
            }

            var token = authHeader.Substring("Bearer ".Length);
            var userId = ValidateTokenAndGetUserId(token);
            if (userId == null)
            {
                return Unauthorized(new { message = "Token expired or invalid" });
            }

            var user = await _context.CinemaUsers.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive);
            if (user == null)
            {
                return NotFound(new { message = "User not found" });
            }

            return Ok(new
            {
                user.UserId,
                user.RoleId,
                user.FullName,
                user.Email,
                user.Phone,
                user.AvatarUrl,
                user.DateOfBirth,
                user.Gender,
                user.IsActive
            });
        }

        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
        {
            var authHeader = Request.Headers["Authorization"].ToString();
            if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
            {
                return Unauthorized(new { message = "Invalid token" });
            }

            var token = authHeader.Substring("Bearer ".Length);
            var userId = ValidateTokenAndGetUserId(token);
            if (userId == null)
            {
                return Unauthorized(new { message = "Token expired or invalid" });
            }

            var user = await _context.CinemaUsers.FindAsync(userId);
            if (user == null)
            {
                return NotFound(new { message = "User not found" });
            }

            user.FullName = dto.FullName ?? user.FullName;
            user.Phone = dto.Phone ?? user.Phone;
            user.DateOfBirth = dto.DateOfBirth ?? user.DateOfBirth;
            user.Gender = dto.Gender ?? user.Gender;
            user.AvatarUrl = dto.AvatarUrl ?? user.AvatarUrl;
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                user.UserId,
                user.RoleId,
                user.FullName,
                user.Email,
                user.Phone,
                user.AvatarUrl,
                user.DateOfBirth,
                user.Gender,
                user.IsActive
            });
        }

        private string GenerateJwtToken(CinemaUser user, string roleName)
        {
            var key = Encoding.ASCII.GetBytes(_configuration["Jwt:SecretKey"] ?? "YourSecretKeyForAuthenticationShouldBeLongEnough");
            var tokenHandler = new JwtSecurityTokenHandler();
            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Name, user.FullName),
                    new Claim(ClaimTypes.Role, roleName)
                }),
                Expires = DateTime.UtcNow.AddDays(7),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };
            var token = tokenHandler.CreateToken(descriptor);
            return tokenHandler.WriteToken(token);
        }

        private int? ValidateTokenAndGetUserId(string token)
        {
            try
            {
                var key = Encoding.ASCII.GetBytes(_configuration["Jwt:SecretKey"] ?? "YourSecretKeyForAuthenticationShouldBeLongEnough");
                var tokenHandler = new JwtSecurityTokenHandler();
                var principal = tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ClockSkew = TimeSpan.Zero
                }, out _);

                var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier);
                return userIdClaim != null ? int.Parse(userIdClaim.Value) : null;
            }
            catch
            {
                return null;
            }
        }

        private async Task<string> ResolveRoleName(byte roleId)
        {
            return await _context.CinemaRoles
                .Where(x => x.RoleId == roleId)
                .Select(x => x.RoleName)
                .FirstOrDefaultAsync() ?? "customer";
        }
    }

    public class RegisterDto
    {
        public byte? RoleId { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
        public string? Phone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
    }

    public class LoginDto
    {
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
    }

    public class UpdateProfileDto
    {
        public string? FullName { get; set; }
        public string? Phone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? AvatarUrl { get; set; }
    }
}
