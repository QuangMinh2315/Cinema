using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.APIService.Controllers
{
    [Route("api/concessions")]
    [ApiController]
    public class ConcessionsController : ControllerBase
    {
        private readonly MySqlDbContext _context;

        public ConcessionsController(MySqlDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] byte? catId)
        {
            var query = _context.CinemaConcessionItems.AsNoTracking().Where(x => x.IsAvailable);
            if (catId.HasValue)
            {
                query = query.Where(x => x.CatId == catId.Value);
            }

            return Ok(await query.OrderBy(x => x.CatId).ThenBy(x => x.ItemName).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ConcessionItemDto dto)
        {
            var item = new CinemaConcessionItem
            {
                CatId = dto.CatId,
                ItemName = dto.ItemName,
                Description = dto.Description,
                Price = dto.Price,
                ImageUrl = dto.ImageUrl,
                IsAvailable = dto.IsAvailable ?? true
            };

            _context.CinemaConcessionItems.Add(item);
            await _context.SaveChangesAsync();
            return Ok(item);
        }
    }

    public class ConcessionItemDto
    {
        public byte CatId { get; set; }
        public string ItemName { get; set; } = "";
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
        public bool? IsAvailable { get; set; }
    }
}
