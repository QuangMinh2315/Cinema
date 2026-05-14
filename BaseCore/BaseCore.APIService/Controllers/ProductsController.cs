using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.APIService.Controllers
{
    [Route("api/products")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly MySqlDbContext _context;

        public ProductsController(MySqlDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? keyword,
            [FromQuery] int? categoryId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] bool activeOnly = true)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.CinemaConcessionItems.AsNoTracking();
            if (activeOnly)
            {
                query = query.Where(x => x.IsAvailable);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var search = keyword.Trim();
                query = query.Where(x => x.ItemName.Contains(search) || (x.Description != null && x.Description.Contains(search)));
            }

            if (categoryId.HasValue)
            {
                if (!TryNormalizeCategoryId(categoryId.Value, out var catId, out var error))
                {
                    return BadRequest(new { message = error });
                }

                query = query.Where(x => x.CatId == catId);
            }

            var totalCount = await query.CountAsync();
            var products = await query
                .OrderBy(x => x.CatId)
                .ThenBy(x => x.ItemName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var categories = await LoadCategories(products.Select(x => x.CatId));
            var items = products.Select(x => ToResponse(x, categories.GetValueOrDefault(x.CatId))).ToList();

            return Ok(new
            {
                items,
                data = items,
                totalCount,
                page,
                pageSize,
                totalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _context.CinemaConcessionItems.AsNoTracking()
                .FirstOrDefaultAsync(x => x.ItemId == id);

            if (product == null)
            {
                return NotFound(new { message = "Product not found" });
            }

            var category = await _context.CinemaConcessionCategories.AsNoTracking()
                .FirstOrDefaultAsync(x => x.CatId == product.CatId);

            return Ok(ToResponse(product, category));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ProductDto dto)
        {
            var validation = await ValidateProduct(dto);
            if (validation != null)
            {
                return validation;
            }

            var product = new CinemaConcessionItem
            {
                CatId = (byte)dto.CategoryId,
                ItemName = dto.Name.Trim(),
                Description = dto.Description,
                Price = dto.Price,
                ImageUrl = dto.ImageUrl,
                IsAvailable = dto.IsAvailable ?? true
            };

            _context.CinemaConcessionItems.Add(product);
            await _context.SaveChangesAsync();

            var category = await _context.CinemaConcessionCategories.AsNoTracking()
                .FirstOrDefaultAsync(x => x.CatId == product.CatId);

            return CreatedAtAction(nameof(GetById), new { id = product.ItemId }, ToResponse(product, category));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] ProductDto dto)
        {
            var product = await _context.CinemaConcessionItems.FindAsync(id);
            if (product == null)
            {
                return NotFound(new { message = "Product not found" });
            }

            var validation = await ValidateProduct(dto);
            if (validation != null)
            {
                return validation;
            }

            product.CatId = (byte)dto.CategoryId;
            product.ItemName = dto.Name.Trim();
            product.Description = dto.Description;
            product.Price = dto.Price;
            product.ImageUrl = dto.ImageUrl;
            product.IsAvailable = dto.IsAvailable ?? product.IsAvailable;

            await _context.SaveChangesAsync();

            var category = await _context.CinemaConcessionCategories.AsNoTracking()
                .FirstOrDefaultAsync(x => x.CatId == product.CatId);

            return Ok(ToResponse(product, category));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.CinemaConcessionItems.FindAsync(id);
            if (product == null)
            {
                return NotFound(new { message = "Product not found" });
            }

            product.IsAvailable = false;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private async Task<IActionResult?> ValidateProduct(ProductDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
            {
                return BadRequest(new { message = "Product name is required" });
            }

            if (!TryNormalizeCategoryId(dto.CategoryId, out var categoryId, out var error))
            {
                return BadRequest(new { message = error });
            }

            if (!await _context.CinemaConcessionCategories.AnyAsync(x => x.CatId == categoryId))
            {
                return BadRequest(new { message = "Category not found" });
            }

            if (dto.Price < 0)
            {
                return BadRequest(new { message = "Price must be greater than or equal to 0" });
            }

            return null;
        }

        private async Task<Dictionary<byte, CinemaConcessionCategory>> LoadCategories(IEnumerable<byte> categoryIds)
        {
            var ids = categoryIds.Distinct().ToList();
            return await _context.CinemaConcessionCategories.AsNoTracking()
                .Where(x => ids.Contains(x.CatId))
                .ToDictionaryAsync(x => x.CatId);
        }

        private static object ToResponse(CinemaConcessionItem product, CinemaConcessionCategory? category)
        {
            return new
            {
                id = product.ItemId,
                itemId = product.ItemId,
                name = product.ItemName,
                itemName = product.ItemName,
                categoryId = product.CatId,
                catId = product.CatId,
                category = category == null
                    ? null
                    : new
                    {
                        id = category.CatId,
                        name = category.CatName
                    },
                description = product.Description,
                price = product.Price,
                stock = product.IsAvailable ? 999 : 0,
                imageUrl = product.ImageUrl,
                isAvailable = product.IsAvailable
            };
        }

        private static bool TryNormalizeCategoryId(int id, out byte categoryId, out string? error)
        {
            if (id < byte.MinValue || id > byte.MaxValue)
            {
                categoryId = 0;
                error = "Category id is invalid";
                return false;
            }

            categoryId = (byte)id;
            error = null;
            return true;
        }
    }

    public class ProductDto
    {
        public string Name { get; set; } = "";
        public int CategoryId { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public bool? IsAvailable { get; set; }
    }
}
