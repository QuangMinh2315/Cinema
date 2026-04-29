using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.APIService.Controllers
{
    [Route("api/promotions")]
    [ApiController]
    public class PromotionsController : ControllerBase
    {
        private readonly MySqlDbContext _context;

        public PromotionsController(MySqlDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] bool activeOnly = true)
        {
            var query = _context.CinemaPromotions.AsNoTracking();
            if (activeOnly)
            {
                var now = DateTime.UtcNow;
                query = query.Where(x => x.IsActive && x.ValidFrom <= now && x.ValidTo >= now);
            }

            return Ok(await query.OrderByDescending(x => x.ValidFrom).ToListAsync());
        }

        [HttpGet("{code}")]
        public async Task<IActionResult> GetByCode(string code)
        {
            var promotion = await _context.CinemaPromotions.AsNoTracking().FirstOrDefaultAsync(x => x.PromoCode == code);
            return promotion == null ? NotFound(new { message = "Promotion not found" }) : Ok(promotion);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PromotionDto dto)
        {
            var promotion = new CinemaPromotion
            {
                PromoCode = dto.PromoCode,
                Description = dto.Description,
                DiscountType = dto.DiscountType,
                DiscountValue = dto.DiscountValue,
                MinOrderAmt = dto.MinOrderAmt,
                MaxDiscount = dto.MaxDiscount,
                UsageLimit = dto.UsageLimit,
                PerUserLimit = dto.PerUserLimit,
                ValidFrom = dto.ValidFrom,
                ValidTo = dto.ValidTo,
                IsActive = dto.IsActive ?? true
            };

            _context.CinemaPromotions.Add(promotion);
            await _context.SaveChangesAsync();
            return Ok(promotion);
        }
    }

    public class PromotionDto
    {
        public string PromoCode { get; set; } = "";
        public string? Description { get; set; }
        public string DiscountType { get; set; } = "percent";
        public decimal DiscountValue { get; set; }
        public decimal MinOrderAmt { get; set; }
        public decimal? MaxDiscount { get; set; }
        public int? UsageLimit { get; set; }
        public byte PerUserLimit { get; set; } = 1;
        public DateTime ValidFrom { get; set; }
        public DateTime ValidTo { get; set; }
        public bool? IsActive { get; set; }
    }
}
