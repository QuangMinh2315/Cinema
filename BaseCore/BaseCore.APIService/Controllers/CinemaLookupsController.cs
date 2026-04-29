using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.APIService.Controllers
{
    [Route("api/cinema-lookups")]
    [ApiController]
    public class CinemaLookupsController : ControllerBase
    {
        private readonly MySqlDbContext _context;

        public CinemaLookupsController(MySqlDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(new
            {
                roles = await _context.CinemaRoles.AsNoTracking().OrderBy(x => x.RoleId).ToListAsync(),
                chains = await _context.CinemaChains.AsNoTracking().OrderBy(x => x.ChainName).ToListAsync(),
                hallTypes = await _context.CinemaHallTypes.AsNoTracking().OrderBy(x => x.HallTypeId).ToListAsync(),
                seatTypes = await _context.CinemaSeatTypes.AsNoTracking().OrderBy(x => x.SeatTypeId).ToListAsync(),
                dayTypes = await _context.CinemaDayTypes.AsNoTracking().OrderBy(x => x.DayTypeId).ToListAsync(),
                genres = await _context.CinemaGenres.AsNoTracking().OrderBy(x => x.GenreName).ToListAsync(),
                countries = await _context.CinemaCountries.AsNoTracking().OrderBy(x => x.CountryName).ToListAsync(),
                concessionCategories = await _context.CinemaConcessionCategories.AsNoTracking().OrderBy(x => x.CatId).ToListAsync(),
                paymentMethods = await _context.CinemaPaymentMethods.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.MethodId).ToListAsync()
            });
        }

        [HttpPost("genres")]
        public async Task<IActionResult> CreateGenre([FromBody] GenreDto dto)
        {
            if (await _context.CinemaGenres.AnyAsync(x => x.GenreName == dto.GenreName))
            {
                return BadRequest(new { message = "Genre already exists" });
            }

            var genre = new CinemaGenre { GenreName = dto.GenNameOrDefault };
            _context.CinemaGenres.Add(genre);
            await _context.SaveChangesAsync();
            return Ok(genre);
        }
    }

    public class GenreDto
    {
        public string GenreName { get; set; } = "";
        public string GenNameOrDefault => GenreName.Trim();
    }
}
