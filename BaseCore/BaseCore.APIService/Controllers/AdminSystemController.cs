using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.APIService.Controllers
{
    [Route("api/admin-system")]
    [ApiController]
    public class AdminSystemController : ControllerBase
    {
        private readonly MySqlDbContext _context;

        public AdminSystemController(MySqlDbContext context)
        {
            _context = context;
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary()
        {
            var now = DateTime.UtcNow;
            var roles = await _context.CinemaRoles.AsNoTracking()
                .OrderBy(x => x.RoleId)
                .Select(x => new
                {
                    x.RoleId,
                    x.RoleName,
                    x.Description,
                    UserCount = _context.CinemaUsers.Count(u => u.RoleId == x.RoleId)
                })
                .ToListAsync();

            return Ok(new
            {
                roles,
                permissions = new[]
                {
                    new { Role = "admin", Scope = "Toàn quyền quản trị người dùng, phim, rạp, booking, báo cáo, voucher và thông báo" },
                    new { Role = "manager", Scope = "Quản lý phòng chiếu, sơ đồ ghế, lịch chiếu và bảng giá tại rạp" },
                    new { Role = "customer", Scope = "Đặt vé, xem lịch sử booking, đánh giá phim và nhận thông báo" }
                },
                sessions = new
                {
                    ActiveSeatLockSessions = await _context.CinemaSeatLocks.Where(x => x.ExpiresAt > now).Select(x => x.SessionId).Distinct().CountAsync(),
                    ActiveSeatLocks = await _context.CinemaSeatLocks.CountAsync(x => x.ExpiresAt > now),
                    ExpiredSeatLocks = await _context.CinemaSeatLocks.CountAsync(x => x.ExpiresAt <= now)
                },
                tokens = new
                {
                    Mode = "JWT",
                    PersistedTokenStore = false,
                    Note = "JWT hiện được phát khi đăng nhập và không lưu access token vào bảng riêng."
                }
            });
        }

        [HttpPost("roles")]
        public async Task<IActionResult> CreateRole([FromBody] AdminRoleDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.RoleName))
            {
                return BadRequest(new { message = "Role name is required" });
            }

            var roleName = dto.RoleName.Trim().ToLower();
            if (await _context.CinemaRoles.AnyAsync(x => x.RoleName == roleName))
            {
                return BadRequest(new { message = "Role already exists" });
            }

            var role = new CinemaRole
            {
                RoleName = roleName,
                Description = dto.Description
            };

            _context.CinemaRoles.Add(role);
            await _context.SaveChangesAsync();
            return Ok(role);
        }

        [HttpPut("roles/{id:int}")]
        public async Task<IActionResult> UpdateRole(byte id, [FromBody] AdminRoleDto dto)
        {
            var role = await _context.CinemaRoles.FindAsync(id);
            if (role == null)
            {
                return NotFound(new { message = "Role not found" });
            }

            if (string.IsNullOrWhiteSpace(dto.RoleName))
            {
                return BadRequest(new { message = "Role name is required" });
            }

            role.RoleName = dto.RoleName.Trim().ToLower();
            role.Description = dto.Description;
            await _context.SaveChangesAsync();
            return Ok(role);
        }

        [HttpDelete("roles/{id:int}")]
        public async Task<IActionResult> DeleteRole(byte id)
        {
            var role = await _context.CinemaRoles.FindAsync(id);
            if (role == null)
            {
                return NotFound(new { message = "Role not found" });
            }

            if (await _context.CinemaUsers.AnyAsync(x => x.RoleId == id))
            {
                return BadRequest(new { message = "Cannot delete role because users are assigned to it" });
            }

            _context.CinemaRoles.Remove(role);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("sessions")]
        public async Task<IActionResult> GetSessions()
        {
            var now = DateTime.UtcNow;
            var items = await (
                from seatLock in _context.CinemaSeatLocks.AsNoTracking()
                join user in _context.CinemaUsers.AsNoTracking() on seatLock.UserId equals user.UserId
                join showtime in _context.CinemaShowtimes.AsNoTracking() on seatLock.ShowtimeId equals showtime.ShowtimeId
                join movie in _context.CinemaMovies.AsNoTracking() on showtime.MovieId equals movie.MovieId
                join hall in _context.CinemaHalls.AsNoTracking() on showtime.HallId equals hall.HallId
                join cinema in _context.Cinemas.AsNoTracking() on hall.CinemaId equals cinema.CinemaId
                join seat in _context.CinemaSeats.AsNoTracking() on seatLock.SeatId equals seat.SeatId
                where seatLock.ExpiresAt > now
                orderby seatLock.LockedAt descending
                select new
                {
                    seatLock.SessionId,
                    seatLock.LockId,
                    seatLock.UserId,
                    user.FullName,
                    user.Email,
                    seatLock.ShowtimeId,
                    MovieTitle = movie.Title,
                    CinemaName = cinema.CinemaName,
                    HallName = hall.HallName,
                    seat.SeatCode,
                    seatLock.LockedAt,
                    seatLock.ExpiresAt
                }).ToListAsync();

            return Ok(items);
        }

        [HttpDelete("sessions/{sessionId}")]
        public async Task<IActionResult> DeleteSession(string sessionId)
        {
            var locks = await _context.CinemaSeatLocks.Where(x => x.SessionId == sessionId).ToListAsync();
            if (locks.Count == 0)
            {
                return NotFound(new { message = "Session not found" });
            }

            _context.CinemaSeatLocks.RemoveRange(locks);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    public class AdminRoleDto
    {
        public string RoleName { get; set; } = "";
        public string? Description { get; set; }
    }
}
