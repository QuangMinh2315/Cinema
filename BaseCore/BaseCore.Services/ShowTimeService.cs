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

        public async Task<IEnumerable<object>> GetAllAsync(int? movieId, int? cinemaId, DateTime? date)
        {
            var query = from showtime in _context.CinemaShowtimes.AsNoTracking()
                        join hall in _context.CinemaHalls.AsNoTracking() on showtime.HallId equals hall.HallId
                        join cinema in _context.Cinemas.AsNoTracking() on hall.CinemaId equals cinema.CinemaId
                        join movie in _context.CinemaMovies.AsNoTracking() on showtime.MovieId equals movie.MovieId
                        select new { showtime, hall, cinema, movie };

            if (movieId.HasValue)
                query = query.Where(x => x.showtime.MovieId == movieId.Value);

            if (cinemaId.HasValue)
                query = query.Where(x => x.cinema.CinemaId == cinemaId.Value);

            if (date.HasValue)
            {
                var day = date.Value.Date;
                var nextDay = day.AddDays(1);
                query = query.Where(x => x.showtime.StartTime >= day && x.showtime.StartTime < nextDay);
            }

            return await query.OrderBy(x => x.showtime.StartTime).ToListAsync();
        }

        public async Task<object?> GetShowtimeDetailsAsync(int id)
        {
            var showtime = await _context.CinemaShowtimes.AsNoTracking()
                .FirstOrDefaultAsync(x => x.ShowtimeId == id);
            
            if (showtime == null) return null;

            // 1. Lấy danh sách ID các ghế đã được đặt (Booking status != cancelled)
            var bookedSeatIds = await _context.CinemaTickets
                .Join(_context.CinemaBookings.Where(b => b.ShowtimeId == id && b.Status != "cancelled"), 
                      t => t.BookingId, 
                      b => b.BookingId, 
                      (t, b) => t.SeatId)
                .ToListAsync();

            // 2. Lấy danh sách ID các ghế đang bị khóa (chưa hết hạn)
            var lockedSeatIds = await _context.CinemaSeatLocks
                .Where(x => x.ShowtimeId == id && x.ExpiresAt > DateTime.UtcNow)
                .Select(x => x.SeatId)
                .ToListAsync();

            // 3. Lấy thông tin tất cả ghế trong phòng chiếu và map trạng thái
            var seats = await _context.CinemaSeats.AsNoTracking()
                .Where(x => x.HallId == showtime.HallId)
                .OrderBy(x => x.RowLabel)
                .ThenBy(x => x.ColNumber)
                .Select(x => new
                {
                    seat = x,
                    status = bookedSeatIds.Contains(x.SeatId) ? "booked" : 
                             lockedSeatIds.Contains(x.SeatId) ? "locked" : "available"
                })
                .ToListAsync();

            return new { showtime, seats };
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
            var expiresAt = DateTime.UtcNow.AddMinutes(minutes <= 0 ? 10 : minutes);
            
            // Xóa các lock đã hết hạn của suất chiếu này để giải phóng DB
            var expiredLocks = _context.CinemaSeatLocks.Where(x => x.ShowtimeId == showtimeId && x.ExpiresAt <= DateTime.UtcNow);
            _context.CinemaSeatLocks.RemoveRange(expiredLocks);

            var locks = seatIds.Distinct().Select(seatId => new CinemaSeatLock
            {
                ShowtimeId = showtimeId,
                SeatId = seatId,
                UserId = userId,
                SessionId = sessionId,
                LockedAt = DateTime.UtcNow,
                ExpiresAt = expiresAt
            }).ToList();

            await _context.CinemaSeatLocks.AddRangeAsync(locks);
            await _context.SaveChangesAsync();
            
            return locks;
        }
    }
}