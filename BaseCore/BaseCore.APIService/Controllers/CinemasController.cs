using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.APIService.Controllers
{
    [Route("api/cinemas")]
    [ApiController]
    public class CinemasController : ControllerBase
    {
        private readonly MySqlDbContext _context;

        public CinemasController(MySqlDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? city)
        {
            var query = _context.Cinemas.AsNoTracking().Where(x => x.IsActive);
            if (!string.IsNullOrWhiteSpace(city))
            {
                query = query.Where(x => x.City == city);
            }

            var results = await query.OrderBy(x => x.City).ThenBy(x => x.CinemaName).ToListAsync();
            var response = results.Select(x => new
            {
                id = x.CinemaId,
                cinemaId = x.CinemaId,
                name = x.CinemaName,
                address = x.Address,
                city = x.City,
                district = x.District,
                imageUrl = x.ImageUrl
            });

            return Ok(response);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var cinema = await _context.Cinemas.AsNoTracking().FirstOrDefaultAsync(x => x.CinemaId == id);
            if (cinema == null)
            {
                return NotFound(new { message = "Cinema not found" });
            }

            var halls = await _context.CinemaHalls.AsNoTracking().Where(x => x.CinemaId == id).ToListAsync();
            return Ok(new { cinema, halls });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CinemaDto dto)
        {
            if (dto.ChainId <= 0)
            {
                return BadRequest(new { message = "ChainId is required" });
            }

            var cinema = new Cinema
            {
                ChainId = dto.ChainId,
                CinemaName = dto.CinemaName,
                Address = dto.Address,
                City = dto.City,
                District = dto.District,
                Phone = dto.Phone,
                Email = dto.Email,
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                MapUrl = dto.MapUrl,
                ImageUrl = dto.ImageUrl,
                IsActive = dto.IsActive ?? true
            };

            _context.Cinemas.Add(cinema);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = cinema.CinemaId }, cinema);
        }

        [HttpPost("{cinemaId:int}/halls")]
        public async Task<IActionResult> CreateHall(int cinemaId, [FromBody] HallDto dto)
        {
            if (!await _context.Cinemas.AnyAsync(x => x.CinemaId == cinemaId))
            {
                return NotFound(new { message = "Cinema not found" });
            }

            var hall = new CinemaHall
            {
                CinemaId = cinemaId,
                HallTypeId = dto.HallTypeId,
                HallName = dto.HallName,
                TotalRows = dto.TotalRows,
                TotalCols = dto.TotalCols,
                TotalSeats = dto.TotalSeats,
                Status = dto.Status ?? "active"
            };

            _context.CinemaHalls.Add(hall);
            await _context.SaveChangesAsync();
            return Ok(hall);
        }

        [HttpGet("halls/{hallId:int}/seats")]
        public async Task<IActionResult> GetSeats(int hallId)
        {
            var seats = await _context.CinemaSeats.AsNoTracking()
                .Where(x => x.HallId == hallId)
                .OrderBy(x => x.RowLabel)
                .ThenBy(x => x.ColNumber)
                .ToListAsync();

            var response = seats.Select(x => new
            {
                id = x.SeatId,
                seatId = x.SeatId,
                hallId = x.HallId,
                seatTypeId = x.SeatTypeId,
                rowLabel = x.RowLabel,
                colNumber = x.ColNumber,
                seatCode = x.SeatCode,
                isActive = x.IsActive
            });

            return Ok(response);
        }

        [HttpPost("halls/{hallId:int}/seats")]
        public async Task<IActionResult> CreateSeat(int hallId, [FromBody] SeatDto dto)
        {
            if (!await _context.CinemaHalls.AnyAsync(x => x.HallId == hallId))
            {
                return NotFound(new { message = "Hall not found" });
            }

            var seat = new CinemaSeat
            {
                HallId = hallId,
                SeatTypeId = dto.SeatTypeId,
                RowLabel = dto.RowLabel,
                ColNumber = dto.ColNumber,
                SeatCode = dto.SeatCode,
                IsActive = dto.IsActive ?? true
            };

            _context.CinemaSeats.Add(seat);
            await _context.SaveChangesAsync();
            return Ok(seat);
        }
    }

    public class CinemaDto
    {
        public int ChainId { get; set; }
        public string CinemaName { get; set; } = "";
        public string Address { get; set; } = "";
        public string City { get; set; } = "";
        public string? District { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string? MapUrl { get; set; }
        public string? ImageUrl { get; set; }
        public bool? IsActive { get; set; }
    }

    public class HallDto
    {
        public byte HallTypeId { get; set; }
        public string HallName { get; set; } = "";
        public byte TotalRows { get; set; }
        public byte TotalCols { get; set; }
        public short TotalSeats { get; set; }
        public string? Status { get; set; }
    }

    public class SeatDto
    {
        public byte SeatTypeId { get; set; }
        public string RowLabel { get; set; } = "";
        public byte ColNumber { get; set; }
        public string SeatCode { get; set; } = "";
        public bool? IsActive { get; set; }
    }
}
