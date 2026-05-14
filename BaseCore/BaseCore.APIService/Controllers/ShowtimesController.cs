using BaseCore.Entities;
using BaseCore.Repository;
using BaseCore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.APIService.Controllers
{
    [Route("api/showtimes")]
    [ApiController]
    public class ShowtimesController : ControllerBase
    {
        private readonly MySqlDbContext _context;
        private readonly IShowtimeService _showtimeService;

        public ShowtimesController(MySqlDbContext context, IShowtimeService showtimeService)
        {
            _context = context;
            _showtimeService = showtimeService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int? movieId, 
            [FromQuery] int? cinemaId, 
            [FromQuery] DateTime? date,
            [FromQuery] int? seatTypeId,
            [FromQuery] int? dayTypeId,
            [FromQuery] int? hallTypeId)
        {
            var response = await _showtimeService.GetAllAsync(movieId, cinemaId, date, seatTypeId, dayTypeId, hallTypeId);
            return Ok(response);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _showtimeService.GetShowtimeDetailsAsync(id);
            if (result == null) return NotFound(new { message = "Showtime not found" });
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ShowtimeDto dto)
        {
            if (!await _context.CinemaMovies.AnyAsync(x => x.MovieId == dto.MovieId))
            {
                return BadRequest(new { message = "Movie not found" });
            }

            if (!await _context.CinemaHalls.AnyAsync(x => x.HallId == dto.HallId))
            {
                return BadRequest(new { message = "Hall not found" });
            }

            var showtime = new CinemaShowtime
            {
                MovieId = dto.MovieId,
                HallId = dto.HallId,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                LanguageType = dto.LanguageType ?? "subtitled",
                IsSpecial = dto.IsSpecial,
                Status = dto.Status ?? "scheduled"
            };

            var result = await _showtimeService.CreateAsync(showtime);
            return CreatedAtAction(nameof(GetById), new { id = result.ShowtimeId }, result);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] ShowtimeDto dto)
        {
            var showtime = await _context.CinemaShowtimes.FindAsync(id);
            if (showtime == null)
            {
                return NotFound(new { message = "Showtime not found" });
            }

            if (!await _context.CinemaMovies.AnyAsync(x => x.MovieId == dto.MovieId))
            {
                return BadRequest(new { message = "Movie not found" });
            }

            if (!await _context.CinemaHalls.AnyAsync(x => x.HallId == dto.HallId))
            {
                return BadRequest(new { message = "Hall not found" });
            }

            showtime.MovieId = dto.MovieId;
            showtime.HallId = dto.HallId;
            showtime.StartTime = dto.StartTime;
            showtime.EndTime = dto.EndTime;
            showtime.LanguageType = dto.LanguageType ?? showtime.LanguageType;
            showtime.IsSpecial = dto.IsSpecial;
            showtime.Status = dto.Status ?? showtime.Status;

            await _context.SaveChangesAsync();
            return Ok(showtime);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var showtime = await _context.CinemaShowtimes.FindAsync(id);
            if (showtime == null)
            {
                return NotFound(new { message = "Showtime not found" });
            }

            if (await _context.CinemaBookings.AnyAsync(x => x.ShowtimeId == id && x.Status != "cancelled"))
            {
                return BadRequest(new { message = "Cannot delete showtime because it has bookings" });
            }

            _context.CinemaSeatLocks.RemoveRange(_context.CinemaSeatLocks.Where(x => x.ShowtimeId == id));
            _context.CinemaShowtimes.Remove(showtime);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpPost("{id:int}/locks")]
        public async Task<IActionResult> LockSeats(int id, [FromBody] SeatLockDto dto)
        {
            if (dto.UserId <= 0 || string.IsNullOrWhiteSpace(dto.SessionId))
            {
                return BadRequest(new { message = "UserId and SessionId are required" });
            }

            try
            {
                var locks = await _showtimeService.LockSeatsAsync(id, dto.UserId, dto.SessionId, dto.SeatIds, dto.Minutes);
                return Ok(locks);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpPost("{id:int}/unlocks")]
        public async Task<IActionResult> UnlockSeats(int id, [FromBody] SeatUnlockDto dto)
        {
            if (dto.UserId <= 0 || string.IsNullOrWhiteSpace(dto.SessionId))
            {
                return BadRequest(new { message = "UserId and SessionId are required" });
            }

            await _showtimeService.UnlockSeatsAsync(id, dto.UserId, dto.SessionId);
            return Ok(new { message = "Seats unlocked" });
        }
    }

    public class SeatUnlockDto
    {
        public int UserId { get; set; }
        public string? SessionId { get; set; }
    }

    public class ShowtimeDto
    {
        public int MovieId { get; set; }
        public int HallId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string? LanguageType { get; set; }
        public bool IsSpecial { get; set; }
        public string? Status { get; set; }
    }

    public class SeatLockDto
    {
        public int UserId { get; set; }
        public string? SessionId { get; set; }
        public int Minutes { get; set; } = 10;
        public List<int> SeatIds { get; set; } = new();
    }
}
