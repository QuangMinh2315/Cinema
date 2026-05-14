using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.APIService.Controllers
{
    [Route("api/reviews")]
    [ApiController]
    public class ReviewsController : ControllerBase
    {
        private readonly MySqlDbContext _context;

        public ReviewsController(MySqlDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? movieId, [FromQuery] bool visibleOnly = false)
        {
            var query =
                from review in _context.CinemaReviews.AsNoTracking()
                join movie in _context.CinemaMovies.AsNoTracking() on review.MovieId equals movie.MovieId
                join user in _context.CinemaUsers.AsNoTracking() on review.UserId equals user.UserId
                select new { review, movie, user };

            if (movieId.HasValue)
            {
                query = query.Where(x => x.review.MovieId == movieId.Value);
            }

            if (visibleOnly)
            {
                query = query.Where(x => x.review.IsVisible);
            }

            var stats = await query
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    count = g.Count(),
                    visibleCount = g.Count(x => x.review.IsVisible),
                    averageRating = g.Average(x => (double)x.review.Rating)
                })
                .FirstOrDefaultAsync();

            var items = await query
                .OrderByDescending(x => x.review.CreatedAt)
                .Select(x => new
                {
                    x.review.ReviewId,
                    x.review.MovieId,
                    MovieTitle = x.movie.Title,
                    x.review.UserId,
                    x.user.FullName,
                    x.user.Email,
                    x.review.Rating,
                    x.review.Comment,
                    x.review.IsVisible,
                    x.review.CreatedAt
                })
                .ToListAsync();

            return Ok(new
            {
                stats = stats ?? new { count = 0, visibleCount = 0, averageRating = 0d },
                items
            });
        }

        [HttpPut("{id:int}/visibility")]
        public async Task<IActionResult> UpdateVisibility(int id, [FromBody] ReviewVisibilityDto dto)
        {
            var review = await _context.CinemaReviews.FindAsync(id);
            if (review == null)
            {
                return NotFound(new { message = "Review not found" });
            }

            review.IsVisible = dto.IsVisible;
            await _context.SaveChangesAsync();
            return Ok(review);
        }

        [HttpPost("{id:int}/reply")]
        public async Task<IActionResult> Reply(int id, [FromBody] ReviewReplyDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Message))
            {
                return BadRequest(new { message = "Reply message is required" });
            }

            var review = await _context.CinemaReviews.AsNoTracking().FirstOrDefaultAsync(x => x.ReviewId == id);
            if (review == null)
            {
                return NotFound(new { message = "Review not found" });
            }

            var movieTitle = await _context.CinemaMovies.AsNoTracking()
                .Where(x => x.MovieId == review.MovieId)
                .Select(x => x.Title)
                .FirstOrDefaultAsync();

            var notification = new CinemaNotification
            {
                UserId = review.UserId,
                Type = "review_reply",
                Title = dto.Title ?? $"Phản hồi đánh giá phim {movieTitle}",
                Message = dto.Message.Trim(),
                SentVia = dto.SentVia ?? "email",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.CinemaNotifications.Add(notification);
            await _context.SaveChangesAsync();
            return Ok(notification);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var review = await _context.CinemaReviews.FindAsync(id);
            if (review == null)
            {
                return NotFound(new { message = "Review not found" });
            }

            _context.CinemaReviews.Remove(review);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    public class ReviewVisibilityDto
    {
        public bool IsVisible { get; set; }
    }

    public class ReviewReplyDto
    {
        public string? Title { get; set; }
        public string Message { get; set; } = "";
        public string? SentVia { get; set; }
    }
}
