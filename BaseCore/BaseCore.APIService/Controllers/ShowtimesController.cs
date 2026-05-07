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
        public async Task<IActionResult> GetAll(
            [FromQuery] int? movieId, 
            [FromQuery] int? cinemaId, 
            [FromQuery] DateTime? date,
            [FromQuery] int? seatTypeId,
            [FromQuery] int? dayTypeId,
            [FromQuery] int? hallTypeId)
        {
            var query =
                from showtime in _context.CinemaShowtimes.AsNoTracking()
                join hall in _context.CinemaHalls.AsNoTracking() on showtime.HallId equals hall.HallId
                join cinema in _context.Cinemas.AsNoTracking() on hall.CinemaId equals cinema.CinemaId
                join movie in _context.CinemaMovies.AsNoTracking() on showtime.MovieId equals movie.MovieId
                join hallType in _context.CinemaHallTypes.AsNoTracking() on hall.HallTypeId equals hallType.HallTypeId
                select new { showtime, hall, cinema, movie, hallType };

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

            if (hallTypeId.HasValue)
            {
                query = query.Where(x => x.hall.HallTypeId == (byte)hallTypeId.Value);
            }

            if (dayTypeId.HasValue)
            {
                // 1: Weekday (Mon-Fri), 2: Weekend (Sat-Sun), 3: Holiday (not implemented yet)
                if (dayTypeId.Value == 1)
                {
                    query = query.Where(x => x.showtime.StartTime.DayOfWeek != DayOfWeek.Saturday && x.showtime.StartTime.DayOfWeek != DayOfWeek.Sunday);
                }
                else if (dayTypeId.Value == 2)
                {
                    query = query.Where(x => x.showtime.StartTime.DayOfWeek == DayOfWeek.Saturday || x.showtime.StartTime.DayOfWeek == DayOfWeek.Sunday);
                }
            }

            if (seatTypeId.HasValue)
            {
                // Filter showtimes where the hall has at least one seat of the specified type
                query = query.Where(x => _context.CinemaSeats.Any(s => s.HallId == x.hall.HallId && s.SeatTypeId == (byte)seatTypeId.Value));
            }

            var results = await query.OrderBy(x => x.showtime.StartTime).ToListAsync();

            // Pre-fetch prices to avoid N+1 queries
            var cinemaIds = results.Select(x => x.cinema.CinemaId).Distinct().ToList();
            var hallTypeIds = results.Select(x => x.hall.HallTypeId).Distinct().ToList();
            var prices = await _context.CinemaTicketPrices
                .AsNoTracking()
                .Where(p => cinemaIds.Contains(p.CinemaId) && hallTypeIds.Contains(p.HallTypeId))
                .ToListAsync();

            // Pre-fetch seat counts per hall
            var hallIds = results.Select(x => x.hall.HallId).Distinct().ToList();
            var seatCountsByHall = await _context.CinemaSeats
                .AsNoTracking()
                .Where(s => hallIds.Contains(s.HallId) && s.IsActive)
                .GroupBy(s => s.HallId)
                .Select(g => new { HallId = g.Key, Total = g.Count() })
                .ToListAsync();
            var seatCountDict = seatCountsByHall.ToDictionary(x => x.HallId, x => x.Total);

            // Pre-fetch booked seat counts per showtime
            var showtimeIds = results.Select(x => x.showtime.ShowtimeId).Distinct().ToList();
            var bookedCountsByShowtime = await _context.CinemaTickets
                .Join(_context.CinemaBookings.Where(b => b.Status != "cancelled"),
                    t => t.BookingId, b => b.BookingId, (t, b) => new { t.SeatId, b.ShowtimeId })
                .Where(x => showtimeIds.Contains(x.ShowtimeId))
                .GroupBy(x => x.ShowtimeId)
                .Select(g => new { ShowtimeId = g.Key, Count = g.Count() })
                .ToListAsync();
            var bookedDict = bookedCountsByShowtime.ToDictionary(x => x.ShowtimeId, x => x.Count);

            // Pre-fetch locked seat counts per showtime
            var lockedCountsByShowtime = await _context.CinemaSeatLocks
                .Where(x => showtimeIds.Contains(x.ShowtimeId) && x.ExpiresAt > DateTime.UtcNow)
                .GroupBy(x => x.ShowtimeId)
                .Select(g => new { ShowtimeId = g.Key, Count = g.Count() })
                .ToListAsync();
            var lockedDict = lockedCountsByShowtime.ToDictionary(x => x.ShowtimeId, x => x.Count);

            // Map to include calculated DayTypeId and normalized properties for the frontend
            var response = results.Select(x =>
            {
                var dId = (x.showtime.StartTime.DayOfWeek == DayOfWeek.Saturday || x.showtime.StartTime.DayOfWeek == DayOfWeek.Sunday) ? 2 : 1;
                var matchingPrices = prices.Where(p => p.CinemaId == x.cinema.CinemaId
                                                 && p.HallTypeId == x.hall.HallTypeId
                                                 && p.DayTypeId == (byte)dId);
                
                var basePrice = matchingPrices.FirstOrDefault(p => p.SeatTypeId == 1)?.BasePrice 
                                ?? matchingPrices.FirstOrDefault()?.BasePrice 
                                ?? prices.FirstOrDefault(p => p.CinemaId == x.cinema.CinemaId && p.DayTypeId == (byte)dId)?.BasePrice
                                ?? prices.FirstOrDefault(p => p.CinemaId == x.cinema.CinemaId)?.BasePrice
                                ?? 0;

                var totalSeats = seatCountDict.GetValueOrDefault(x.hall.HallId, 0);
                var bookedSeats = bookedDict.GetValueOrDefault(x.showtime.ShowtimeId, 0);
                var lockedSeats = lockedDict.GetValueOrDefault(x.showtime.ShowtimeId, 0);
                var availableSeats = Math.Max(0, totalSeats - bookedSeats - lockedSeats);

                return new
                {
                    showtime = new
                    {
                        id = x.showtime.ShowtimeId,
                        showtimeId = x.showtime.ShowtimeId,
                        movieId = x.showtime.MovieId,
                        hallId = x.showtime.HallId,
                        startTime = x.showtime.StartTime,
                        endTime = x.showtime.EndTime,
                        languageType = x.showtime.LanguageType,
                        isSpecial = x.showtime.IsSpecial,
                        status = x.showtime.Status,
                        basePrice = basePrice,
                        availableSeats = availableSeats,
                        totalSeats = totalSeats
                    },
                    hall = new
                    {
                        id = x.hall.HallId,
                        hallId = x.hall.HallId,
                        cinemaId = x.hall.CinemaId,
                        name = x.hall.HallName,
                        hallTypeId = x.hall.HallTypeId,
                        screenFormatId = (int)x.hall.HallTypeId // Mapping hall type to screen format
                    },
                    cinema = new
                    {
                        id = x.cinema.CinemaId,
                        cinemaId = x.cinema.CinemaId,
                        name = x.cinema.CinemaName,
                        address = x.cinema.Address
                    },
                    movie = new
                    {
                        id = x.movie.MovieId,
                        title = x.movie.Title,
                        durationMins = x.movie.DurationMins,
                        posterUrl = x.movie.PosterUrl
                    },
                    hallType = new
                    {
                        id = x.hallType.HallTypeId,
                        name = x.hallType.TypeName
                    },
                    dayTypeId = dId
                };
            });

            return Ok(response);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var showtime = await _context.CinemaShowtimes.AsNoTracking().FirstOrDefaultAsync(x => x.ShowtimeId == id);
            if (showtime == null)
            {
                return NotFound(new { message = "Showtime not found" });
            }

            var hall = await _context.CinemaHalls.AsNoTracking().FirstOrDefaultAsync(x => x.HallId == showtime.HallId);
            int cinemaIdToFetch = hall?.CinemaId ?? 0;
            var cinema = await _context.Cinemas.AsNoTracking().FirstOrDefaultAsync(x => x.CinemaId == cinemaIdToFetch);

            var dId = (showtime.StartTime.DayOfWeek == DayOfWeek.Saturday || showtime.StartTime.DayOfWeek == DayOfWeek.Sunday) ? 2 : 1;

            // Get all prices for this cinema and hall type on this day type
            int targetCinemaId = cinema?.CinemaId ?? 0;
            byte targetHallTypeId = hall?.HallTypeId ?? 0;

            var prices = await _context.CinemaTicketPrices
                .AsNoTracking()
                .Where(p => p.CinemaId == targetCinemaId && p.HallTypeId == targetHallTypeId && p.DayTypeId == (byte)dId)
                .ToListAsync();

            var basePrice = prices.FirstOrDefault(p => p.SeatTypeId == 1)?.BasePrice ?? 0;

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
                .ToListAsync();

            var responseSeats = seats.Select(x => new
            {
                id = x.SeatId,
                seatId = x.SeatId,
                rowLabel = x.RowLabel,
                colNumber = x.ColNumber,
                seatCode = x.SeatCode,
                seatTypeId = x.SeatTypeId,
                status = bookedSeatIds.Contains(x.SeatId) ? "booked" : lockedSeatIds.Contains(x.SeatId) ? "locked" : "available",
                finalPrice = prices.FirstOrDefault(p => p.SeatTypeId == x.SeatTypeId)?.BasePrice ?? basePrice
            }).ToList();

            return Ok(new
            {
                showtime = new
                {
                    id = showtime.ShowtimeId,
                    showtimeId = showtime.ShowtimeId,
                    movieId = showtime.MovieId,
                    hallId = showtime.HallId,
                    startTime = showtime.StartTime,
                    endTime = showtime.EndTime,
                    basePrice = basePrice
                },
                seats = responseSeats
            });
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