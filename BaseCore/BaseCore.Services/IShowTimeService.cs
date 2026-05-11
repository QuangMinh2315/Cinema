using BaseCore.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BaseCore.Services
{
    public interface IShowtimeService
    {
        Task<IEnumerable<object>> GetAllAsync(int? movieId, int? cinemaId, DateTime? date, int? seatTypeId = null, int? dayTypeId = null, int? hallTypeId = null);
        Task<object?> GetShowtimeDetailsAsync(int id);
        Task<CinemaShowtime> CreateAsync(CinemaShowtime showtime);
        Task<List<CinemaSeatLock>> LockSeatsAsync(int showtimeId, int userId, string sessionId, List<int> seatIds, int minutes);
        Task UnlockSeatsAsync(int showtimeId, int userId, string sessionId);
    }
}