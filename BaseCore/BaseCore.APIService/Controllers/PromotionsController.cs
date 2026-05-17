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

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var promotion = await _context.CinemaPromotions.AsNoTracking().FirstOrDefaultAsync(x => x.PromoId == id);
            return promotion == null ? NotFound(new { message = "Promotion not found" }) : Ok(promotion);
        }

        [HttpGet("{code}")]
        public async Task<IActionResult> GetByCode(string code)
        {
            var normalizedCode = NormalizePromoCode(code);
            var promotion = await _context.CinemaPromotions.AsNoTracking().FirstOrDefaultAsync(x => x.PromoCode == normalizedCode);
            return promotion == null ? NotFound(new { message = "Promotion not found" }) : Ok(promotion);
        }

        [HttpGet("vouchers/{code}")]
        public Task<IActionResult> GetVoucher(string code)
        {
            return GetByCode(code);
        }

        [HttpPost("validate")]
        public async Task<IActionResult> ValidateVoucher([FromBody] PromotionValidationDto dto)
        {
            var validation = await ValidatePromotionForOrder(dto.PromoCode, dto.UserId, dto.OrderAmount);
            if (!validation.IsValid)
            {
                return BadRequest(new { message = validation.Message });
            }

            return Ok(new
            {
                promotion = validation.Promotion,
                discountAmount = validation.DiscountAmount,
                finalAmount = Math.Max(0, dto.OrderAmount - validation.DiscountAmount),
                message = "Voucher is valid"
            });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PromotionDto dto)
        {
            var validation = await Validate(dto);
            if (validation != null)
            {
                return validation;
            }

            var promotion = new CinemaPromotion
            {
                PromoCode = dto.PromoCode.Trim().ToUpper(),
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

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] PromotionDto dto)
        {
            var promotion = await _context.CinemaPromotions.FindAsync(id);
            if (promotion == null)
            {
                return NotFound(new { message = "Promotion not found" });
            }

            var validation = await Validate(dto, id);
            if (validation != null)
            {
                return validation;
            }

            promotion.PromoCode = dto.PromoCode.Trim().ToUpper();
            promotion.Description = dto.Description;
            promotion.DiscountType = dto.DiscountType;
            promotion.DiscountValue = dto.DiscountValue;
            promotion.MinOrderAmt = dto.MinOrderAmt;
            promotion.MaxDiscount = dto.MaxDiscount;
            promotion.UsageLimit = dto.UsageLimit;
            promotion.PerUserLimit = dto.PerUserLimit;
            promotion.ValidFrom = dto.ValidFrom;
            promotion.ValidTo = dto.ValidTo;
            promotion.IsActive = dto.IsActive ?? promotion.IsActive;

            await _context.SaveChangesAsync();
            return Ok(promotion);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var promotion = await _context.CinemaPromotions.FindAsync(id);
            if (promotion == null)
            {
                return NotFound(new { message = "Promotion not found" });
            }

            promotion.IsActive = false;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private async Task<IActionResult?> Validate(PromotionDto dto, int? currentId = null)
        {
            if (string.IsNullOrWhiteSpace(dto.PromoCode))
            {
                return BadRequest(new { message = "Promotion code is required" });
            }

            var code = dto.PromoCode.Trim().ToUpper();
            if (await _context.CinemaPromotions.AnyAsync(x => x.PromoCode == code && (!currentId.HasValue || x.PromoId != currentId.Value)))
            {
                return BadRequest(new { message = "Promotion code already exists" });
            }

            if (dto.DiscountType != "percent" && dto.DiscountType != "fixed" && dto.DiscountType != "free_combo")
            {
                return BadRequest(new { message = "Discount type is invalid" });
            }

            if (dto.DiscountValue < 0 || dto.MinOrderAmt < 0)
            {
                return BadRequest(new { message = "Discount and minimum order must be greater than or equal to 0" });
            }

            if (dto.ValidTo < dto.ValidFrom)
            {
                return BadRequest(new { message = "Valid to must be after valid from" });
            }

            return null;
        }

        private async Task<PromotionValidationResult> ValidatePromotionForOrder(string? promoCode, int userId, decimal orderAmount)
        {
            if (string.IsNullOrWhiteSpace(promoCode))
            {
                return PromotionValidationResult.Invalid("Promotion code is required");
            }

            if (userId <= 0)
            {
                return PromotionValidationResult.Invalid("User is required to use voucher");
            }

            var code = NormalizePromoCode(promoCode);
            var promotion = await _context.CinemaPromotions.FirstOrDefaultAsync(x => x.PromoCode == code);
            if (promotion == null)
            {
                return PromotionValidationResult.Invalid("Voucher not found");
            }

            var now = DateTime.UtcNow;
            if (!promotion.IsActive)
            {
                return PromotionValidationResult.Invalid("Voucher is not active");
            }

            if (promotion.ValidFrom > now)
            {
                return PromotionValidationResult.Invalid("Voucher is not active yet");
            }

            if (promotion.ValidTo < now)
            {
                return PromotionValidationResult.Invalid("Voucher has expired");
            }

            if (promotion.UsageLimit.HasValue && promotion.TotalUses >= promotion.UsageLimit.Value)
            {
                return PromotionValidationResult.Invalid("Voucher usage limit has been reached");
            }

            if (orderAmount < promotion.MinOrderAmt)
            {
                return PromotionValidationResult.Invalid($"Minimum order amount is {promotion.MinOrderAmt:n0}");
            }

            var userUses = await _context.CinemaPromoUsages.CountAsync(x => x.PromoId == promotion.PromoId && x.UserId == userId);
            if (userUses >= promotion.PerUserLimit)
            {
                return PromotionValidationResult.Invalid("You have reached the usage limit for this voucher");
            }

            var discountAmount = CalculateDiscount(promotion, orderAmount);
            if (discountAmount <= 0)
            {
                return PromotionValidationResult.Invalid("Voucher does not apply to this order");
            }

            return PromotionValidationResult.Valid(promotion, discountAmount);
        }

        private static decimal CalculateDiscount(CinemaPromotion promotion, decimal orderAmount)
        {
            if (orderAmount <= 0)
            {
                return 0;
            }

            decimal discountAmount;
            if (promotion.DiscountType == "percent")
            {
                discountAmount = orderAmount * promotion.DiscountValue / 100m;
                if (promotion.MaxDiscount.HasValue)
                {
                    discountAmount = Math.Min(discountAmount, promotion.MaxDiscount.Value);
                }
            }
            else
            {
                discountAmount = promotion.DiscountValue;
            }

            discountAmount = Math.Min(discountAmount, orderAmount);
            return Math.Round(discountAmount, 0, MidpointRounding.AwayFromZero);
        }

        private static string NormalizePromoCode(string code)
        {
            return code.Trim().ToUpperInvariant();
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

    public class PromotionValidationDto
    {
        public string? PromoCode { get; set; }
        public int UserId { get; set; }
        public decimal OrderAmount { get; set; }
    }

    internal class PromotionValidationResult
    {
        public bool IsValid { get; private set; }
        public string Message { get; private set; } = "";
        public CinemaPromotion? Promotion { get; private set; }
        public decimal DiscountAmount { get; private set; }

        public static PromotionValidationResult Valid(CinemaPromotion promotion, decimal discountAmount)
        {
            return new PromotionValidationResult
            {
                IsValid = true,
                Promotion = promotion,
                DiscountAmount = discountAmount
            };
        }

        public static PromotionValidationResult Invalid(string message)
        {
            return new PromotionValidationResult
            {
                IsValid = false,
                Message = message
            };
        }
    }
}
