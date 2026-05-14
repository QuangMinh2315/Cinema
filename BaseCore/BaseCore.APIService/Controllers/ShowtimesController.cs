using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.APIService.Controllers
{
    [Route("api/showtimes")]
    [ApiController]
    public class ShowtimesController : ControllerBase
    {
        private readonly MySqlDbContext _context;

        public ShowtimesController(MySqlDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? movieId, [FromQuery] int? cinemaId, [FromQuery] DateTime? date)
        {
            var query =
                from showtime in _context.CinemaShowtimes.AsNoTracking()
                join hall in _context.CinemaHalls.AsNoTracking() on showtime.HallId equals hall.HallId
                join cinema in _context.Cinemas.AsNoTracking() on hall.CinemaId equals cinema.CinemaId
                join movie in _context.CinemaMovies.AsNoTracking() on showtime.MovieId equals movie.MovieId
                select new { showtime, hall, cinema, movie };

            if (movieId.HasValue)
            {
                query = query.Where(x => x.showtime.MovieId == movieId.Value);
            }

            if (cinemaId.HasValue)
            {
                query = query.Where(x => x.cinema.CinemaId == cinemaId.Value);
            }

            if (date.HasValue)
            {
                var day = date.Value.Date;
                var nextDay = day.AddDays(1);
                query = query.Where(x => x.showtime.StartTime >= day && x.showtime.StartTime < nextDay);
            }

            return Ok(await query.OrderBy(x => x.showtime.StartTime).ToListAsync());
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var showtime = await _context.CinemaShowtimes.AsNoTracking().FirstOrDefaultAsync(x => x.ShowtimeId == id);
            if (showtime == null)
            {
                return NotFound(new { message = "Showtime not found" });
            }

            var bookedSeatIds = await _context.CinemaTickets
                .Join(_context.CinemaBookings.Where(b => b.ShowtimeId == id && b.Status != "cancelled"), t => t.BookingId, b => b.BookingId, (t, b) => t.SeatId)
                .ToListAsync();
            var lockedSeatIds = await _context.CinemaSeatLocks
                .Where(x => x.ShowtimeId == id && x.ExpiresAt > DateTime.UtcNow)
                .Select(x => x.SeatId)
                .ToListAsync();
            var seats = await _context.CinemaSeats.AsNoTracking()
                .Where(x => x.HallId == showtime.HallId)
                .OrderBy(x => x.RowLabel)
                .ThenBy(x => x.ColNumber)
                .Select(x => new
                {
                    seat = x,
                    status = bookedSeatIds.Contains(x.SeatId) ? "booked" : lockedSeatIds.Contains(x.SeatId) ? "locked" : "available"
                })
                .ToListAsync();

            return Ok(new { showtime, seats });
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
                Status = dto.Status ?? "scheduled",
                CreatedAt = DateTime.UtcNow
            };

            _context.CinemaShowtimes.Add(showtime);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = showtime.ShowtimeId }, showtime);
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

            var expiresAt = DateTime.UtcNow.AddMinutes(dto.Minutes <= 0 ? 10 : dto.Minutes);
            var locks = dto.SeatIds.Distinct().Select(seatId => new CinemaSeatLock
            {
                ShowtimeId = id,
                SeatId = seatId,
                UserId = dto.UserId,
                SessionId = dto.SessionId,
                LockedAt = DateTime.UtcNow,
                ExpiresAt = expiresAt
            }).ToList();

            _context.CinemaSeatLocks.RemoveRange(_context.CinemaSeatLocks.Where(x => x.ShowtimeId == id && x.ExpiresAt <= DateTime.UtcNow));
            _context.CinemaSeatLocks.AddRange(locks);
            await _context.SaveChangesAsync();
            return Ok(locks);
        }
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
