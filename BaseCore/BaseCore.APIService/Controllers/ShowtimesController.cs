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
        private readonly IShowtimeService _showtimeService;

        public ShowtimesController(IShowtimeService showtimeService)
        {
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