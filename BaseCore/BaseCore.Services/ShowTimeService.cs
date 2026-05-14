using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BaseCore.Services
{
    public class ShowtimeService : IShowtimeService
    {
        private readonly MySqlDbContext _context;

        public ShowtimeService(MySqlDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<object>> GetAllAsync(int? movieId, int? cinemaId, DateTime? date, int? seatTypeId = null, int? dayTypeId = null, int? hallTypeId = null)
        {
            var query =
                from showtime in _context.CinemaShowtimes.AsNoTracking()
                join hall in _context.CinemaHalls.AsNoTracking() on showtime.HallId equals hall.HallId
                join cinema in _context.Cinemas.AsNoTracking() on hall.CinemaId equals cinema.CinemaId
                join movie in _context.CinemaMovies.AsNoTracking() on showtime.MovieId equals movie.MovieId
                join hallType in _context.CinemaHallTypes.AsNoTracking() on hall.HallTypeId equals hallType.HallTypeId
                select new { showtime, hall, cinema, movie, hallType };

            if (movieId.HasValue) query = query.Where(x => x.showtime.MovieId == movieId.Value);
            if (cinemaId.HasValue) query = query.Where(x => x.cinema.CinemaId == cinemaId.Value);
            if (date.HasValue)
            {
                var day = date.Value.Date;
                var nextDay = day.AddDays(1);
                query = query.Where(x => x.showtime.StartTime >= day && x.showtime.StartTime < nextDay);
            }
            if (hallTypeId.HasValue) query = query.Where(x => x.hall.HallTypeId == (byte)hallTypeId.Value);

            if (dayTypeId.HasValue)
            {
                if (dayTypeId.Value == 1)
                    query = query.Where(x => x.showtime.StartTime.DayOfWeek != DayOfWeek.Saturday && x.showtime.StartTime.DayOfWeek != DayOfWeek.Sunday);
                else if (dayTypeId.Value == 2)
                    query = query.Where(x => x.showtime.StartTime.DayOfWeek == DayOfWeek.Saturday || x.showtime.StartTime.DayOfWeek == DayOfWeek.Sunday);
            }

            if (seatTypeId.HasValue)
                query = query.Where(x => _context.CinemaSeats.Any(s => s.HallId == x.hall.HallId && s.SeatTypeId == (byte)seatTypeId.Value));

            var results = await query.OrderBy(x => x.showtime.StartTime).ToListAsync();

            var cinemaIds = results.Select(x => x.cinema.CinemaId).Distinct().ToList();
            var hallTypeIds = results.Select(x => x.hall.HallTypeId).Distinct().ToList();
            var prices = await _context.CinemaTicketPrices.AsNoTracking()
                .Where(p => cinemaIds.Contains(p.CinemaId) && hallTypeIds.Contains(p.HallTypeId))
                .ToListAsync();

            var hallIds = results.Select(x => x.hall.HallId).Distinct().ToList();
            var seatCountDict = (await _context.CinemaSeats.AsNoTracking()
                .Where(s => hallIds.Contains(s.HallId) && s.IsActive)
                .GroupBy(s => s.HallId)
                .Select(g => new { HallId = g.Key, Total = g.Count() })
                .ToListAsync())
                .ToDictionary(x => x.HallId, x => x.Total);

            var showtimeIds = results.Select(x => x.showtime.ShowtimeId).Distinct().ToList();
            var bookedDict = (await _context.CinemaTickets
                .Join(_context.CinemaBookings.Where(b => b.Status != "cancelled"), t => t.BookingId, b => b.BookingId, (t, b) => new { t.SeatId, b.ShowtimeId })
                .Where(x => showtimeIds.Contains(x.ShowtimeId))
                .GroupBy(x => x.ShowtimeId)
                .Select(g => new { ShowtimeId = g.Key, Count = g.Count() })
                .ToListAsync())
                .ToDictionary(x => x.ShowtimeId, x => x.Count);

            var lockedDict = (await _context.CinemaSeatLocks
                .Where(x => showtimeIds.Contains(x.ShowtimeId) && x.ExpiresAt > DateTime.UtcNow)
                .GroupBy(x => x.ShowtimeId)
                .Select(g => new { ShowtimeId = g.Key, Count = g.Count() })
                .ToListAsync())
                .ToDictionary(x => x.ShowtimeId, x => x.Count);

            return results.Select(x =>
            {
                var dId = (x.showtime.StartTime.DayOfWeek == DayOfWeek.Saturday || x.showtime.StartTime.DayOfWeek == DayOfWeek.Sunday) ? 2 : 1;
                var matchingPrices = prices.Where(p => p.CinemaId == x.cinema.CinemaId && p.HallTypeId == x.hall.HallTypeId && p.DayTypeId == (byte)dId);
                var basePrice = matchingPrices.FirstOrDefault(p => p.SeatTypeId == 1)?.BasePrice 
                                ?? matchingPrices.FirstOrDefault()?.BasePrice 
                                ?? prices.FirstOrDefault(p => p.CinemaId == x.cinema.CinemaId && p.DayTypeId == (byte)dId)?.BasePrice
                                ?? 0;

                var totalSeats = seatCountDict.GetValueOrDefault(x.hall.HallId, 0);
                var bookedSeats = bookedDict.GetValueOrDefault(x.showtime.ShowtimeId, 0);
                var lockedSeats = lockedDict.GetValueOrDefault(x.showtime.ShowtimeId, 0);

                return new
                {
                    showtime = new { id = x.showtime.ShowtimeId, x.showtime.ShowtimeId, x.showtime.MovieId, x.showtime.HallId, x.showtime.StartTime, x.showtime.EndTime, x.showtime.LanguageType, x.showtime.IsSpecial, x.showtime.Status, basePrice, availableSeats = Math.Max(0, totalSeats - bookedSeats - lockedSeats), totalSeats },
                    hall = new { id = x.hall.HallId, x.hall.HallId, x.hall.CinemaId, name = x.hall.HallName, x.hall.HallTypeId, screenFormatId = (int)x.hall.HallTypeId },
                    cinema = new { id = x.cinema.CinemaId, x.cinema.CinemaId, name = x.cinema.CinemaName, x.cinema.Address },
                    movie = new { id = x.movie.MovieId, x.movie.Title, x.movie.DurationMins, x.movie.PosterUrl },
                    hallType = new { id = x.hallType.HallTypeId, name = x.hallType.TypeName },
                    dayTypeId = dId
                };
            });
        }

        public async Task<object?> GetShowtimeDetailsAsync(int id)
        {
            var showtime = await _context.CinemaShowtimes.AsNoTracking().FirstOrDefaultAsync(x => x.ShowtimeId == id);
            if (showtime == null) return null;

            var hall = await _context.CinemaHalls.AsNoTracking().FirstOrDefaultAsync(x => x.HallId == showtime.HallId);
            int cinemaIdToFetch = hall?.CinemaId ?? 0;
            var cinema = await _context.Cinemas.AsNoTracking().FirstOrDefaultAsync(x => x.CinemaId == cinemaIdToFetch);
            var dId = (showtime.StartTime.DayOfWeek == DayOfWeek.Saturday || showtime.StartTime.DayOfWeek == DayOfWeek.Sunday) ? 2 : 1;

            int targetCinemaId = cinema?.CinemaId ?? 0;
            int targetHallTypeId = hall?.HallTypeId ?? 0;

            var prices = await _context.CinemaTicketPrices.AsNoTracking()
                .Where(p => p.CinemaId == targetCinemaId && p.HallTypeId == targetHallTypeId && p.DayTypeId == (byte)dId)
                .ToListAsync();

            var basePrice = prices.FirstOrDefault(p => p.SeatTypeId == 1)?.BasePrice ?? 0;
            var bookedSeatIds = await _context.CinemaTickets.Join(_context.CinemaBookings.Where(b => b.ShowtimeId == id && b.Status != "cancelled"), t => t.BookingId, b => b.BookingId, (t, b) => t.SeatId).ToListAsync();
            var lockedSeatIds = await _context.CinemaSeatLocks.Where(x => x.ShowtimeId == id && x.ExpiresAt > DateTime.UtcNow).Select(x => x.SeatId).ToListAsync();

            var responseSeats = (await _context.CinemaSeats.AsNoTracking().Where(x => x.HallId == showtime.HallId).OrderBy(x => x.RowLabel).ThenBy(x => x.ColNumber).ToListAsync())
                .Select(x => new
                {
                    id = x.SeatId, x.SeatId, x.RowLabel, x.ColNumber, x.SeatCode, x.SeatTypeId,
                    status = bookedSeatIds.Contains(x.SeatId) ? "booked" : lockedSeatIds.Contains(x.SeatId) ? "locked" : "available",
                    finalPrice = prices.FirstOrDefault(p => p.SeatTypeId == x.SeatTypeId)?.BasePrice ?? basePrice
                }).ToList();

            return new { showtime = new { id = showtime.ShowtimeId, showtime.ShowtimeId, showtime.MovieId, showtime.HallId, showtime.StartTime, showtime.EndTime, basePrice }, seats = responseSeats };
        }

        public async Task<CinemaShowtime> CreateAsync(CinemaShowtime showtime)
        {
            showtime.CreatedAt = DateTime.UtcNow;
            _context.CinemaShowtimes.Add(showtime);
            await _context.SaveChangesAsync();
            return showtime;
        }

        public async Task<List<CinemaSeatLock>> LockSeatsAsync(int showtimeId, int userId, string sessionId, List<int> seatIds, int minutes)
        {
            // 1. Clean up expired locks first
            var expiredLocks = _context.CinemaSeatLocks.Where(x => x.ShowtimeId == showtimeId && x.ExpiresAt <= DateTime.UtcNow);
            _context.CinemaSeatLocks.RemoveRange(expiredLocks);
            await _context.SaveChangesAsync();

            // 2. Check if any seats are already booked (confirmed)
            var bookedSeatIds = await _context.CinemaTickets
                .Join(_context.CinemaBookings.Where(b => b.ShowtimeId == showtimeId && b.Status != "cancelled"), 
                      t => t.BookingId, b => b.BookingId, (t, b) => t.SeatId)
                .Where(seatId => seatIds.Contains(seatId))
                .ToListAsync();

            if (bookedSeatIds.Any())
            {
                throw new InvalidOperationException($"Một số ghế đã được đặt bởi người khác: {string.Join(", ", bookedSeatIds)}");
            }

            // 3. Check if any seats are already locked by others
            var alreadyLockedSeatIds = await _context.CinemaSeatLocks
                .Where(x => x.ShowtimeId == showtimeId && seatIds.Contains(x.SeatId) && x.ExpiresAt > DateTime.UtcNow && x.SessionId != sessionId)
                .Select(x => x.SeatId)
                .ToListAsync();

            if (alreadyLockedSeatIds.Any())
            {
                throw new InvalidOperationException($"Một số ghế đang được người khác giữ: {string.Join(", ", alreadyLockedSeatIds)}");
            }

            // 4. Create new locks
            var expiresAt = DateTime.UtcNow.AddMinutes(minutes <= 0 ? 10 : minutes);
            var locks = seatIds.Distinct().Select(seatId => new CinemaSeatLock
            {
                ShowtimeId = showtimeId,
                SeatId = seatId,
                UserId = userId,
                SessionId = sessionId,
                LockedAt = DateTime.UtcNow,
                ExpiresAt = expiresAt
            }).ToList();

            try
            {
                await _context.CinemaSeatLocks.AddRangeAsync(locks);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // In case of a race condition between check and save
                throw new InvalidOperationException("Ghế bạn chọn vừa có người khác giữ. Vui lòng chọn ghế khác.");
            }

            return locks;
        }

        public async Task UnlockSeatsAsync(int showtimeId, int userId, string sessionId)
        {
            var locks = _context.CinemaSeatLocks.Where(x => x.ShowtimeId == showtimeId && x.UserId == userId && x.SessionId == sessionId);
            _context.CinemaSeatLocks.RemoveRange(locks);
            await _context.SaveChangesAsync();
        }
    }
}