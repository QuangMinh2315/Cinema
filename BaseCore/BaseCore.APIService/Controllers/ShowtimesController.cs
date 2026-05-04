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

            // Normalize showtime statuses so frontend gets consistent 'scheduled'/'cancelled' values
            var results = await query.OrderBy(x => x.showtime.StartTime).ToListAsync();
            var normalized = results.Select(x => new
            {
                showtime = new
                {
                    x.showtime.ShowtimeId,
                    x.showtime.MovieId,
                    x.showtime.HallId,
                    x.showtime.StartTime,
                    x.showtime.EndTime,
                    x.showtime.LanguageType,
                    x.showtime.IsSpecial,
                    status = NormalizeShowtimeStatus(x.showtime.Status),
                    x.showtime.CreatedAt
                },
                x.hall,
                x.cinema,
                x.movie
            }).ToList();
            return Ok(normalized);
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

        // Normalize DB status (Active/active) -> 'scheduled' for frontend
        private static string NormalizeShowtimeStatus(string? status)
        {
            return status?.ToLowerInvariant() switch
            {
                "active" or "scheduled" or null => "scheduled",
                "cancelled" or "cancel" => "cancelled",
                "finished" or "done" or "ended" => "finished",
                _ => status ?? "scheduled"
            };
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ShowtimeDto dto)
        {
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
