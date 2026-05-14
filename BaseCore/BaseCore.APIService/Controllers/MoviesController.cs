using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.APIService.Controllers
{
    [Route("api/movies")]
    [ApiController]
    public class MoviesController : ControllerBase
    {
        private readonly MySqlDbContext _context;

        public MoviesController(MySqlDbContext context)
        {
            _context = context;
        }

        private static string? NormalizeStatusForStorage(string? status)
        {
            if (string.IsNullOrWhiteSpace(status)) return null;
            return status.ToLowerInvariant() switch
            {
                "now_showing" or "nowshowing" => "NowShowing",
                "coming_soon" or "comingsoon" => "ComingSoon",
                "ended" => "Ended",
                _ => status
            };
        }

        private static string? NormalizeStatusForClient(string? status)
        {
            if (string.IsNullOrWhiteSpace(status)) return status;
            return status.ToLowerInvariant() switch
            {
                "now_showing" or "nowshowing" => "now_showing",
                "coming_soon" or "comingsoon" => "coming_soon",
                "ended" => "ended",
                _ => status
            };
        }

        private static string[] GetStatusAliases(string? status)
        {
            var normalized = NormalizeStatusForStorage(status);
            if (string.IsNullOrWhiteSpace(normalized)) return Array.Empty<string>();

            return normalized switch
            {
                "NowShowing" => new[] { "NowShowing", "now_showing", "nowshowing" },
                "ComingSoon" => new[] { "ComingSoon", "coming_soon", "comingsoon" },
                "Ended" => new[] { "Ended", "ended" },
                _ => new[] { normalized }
            };
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? keyword, [FromQuery] string? status, [FromQuery] int? cinemaId, [FromQuery] int page = 1, [FromQuery] int pageSize = 12)
        {
            var query = _context.CinemaMovies.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(x => x.Title.Contains(keyword) || (x.TitleEn != null && x.TitleEn.Contains(keyword)));
            }

            var statusAliases = GetStatusAliases(status);
            if (statusAliases.Length > 0)
            {
                query = query.Where(x => statusAliases.Contains(x.Status));
            }

            if (cinemaId.HasValue)
            {
                var movieIds = _context.CinemaShowtimes
                    .Join(_context.CinemaHalls, s => s.HallId, h => h.HallId, (s, h) => new { s.MovieId, h.CinemaId })
                    .Where(x => x.CinemaId == cinemaId.Value)
                    .Select(x => x.MovieId)
                    .Distinct();
                
                query = query.Where(m => movieIds.Contains(m.MovieId));
            }

            var movies = await query
                .OrderByDescending(x => x.ReleaseDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var movieIdsList = movies.Select(m => m.MovieId).ToList();
            var movieGenres = await _context.CinemaMovieGenres
                .Where(mg => movieIdsList.Contains(mg.MovieId))
                .Join(_context.CinemaGenres, mg => mg.GenreId, g => g.GenreId, (mg, g) => new { mg.MovieId, g.GenreName })
                .ToListAsync();
            var totalCount = await query.CountAsync();
            var items = movies.Select(x => new
            {
                id = x.MovieId,
                movieId = x.MovieId,
                title = x.Title,
                titleEn = x.TitleEn,
                durationMins = x.DurationMins,
                releaseDate = x.ReleaseDate,
                synopsis = x.Synopsis,
                director = x.Director,
                castMembers = x.CastMembers,
                language = x.Language,
                subtitle = x.Subtitle,
                posterUrl = x.PosterUrl,
                bannerUrl = x.BannerUrl,
                trailerUrl = x.TrailerUrl,
                imdbRating = x.ImdbRating,
                status = NormalizeStatusForClient(x.Status),
                genres = movieGenres.Where(mg => mg.MovieId == x.MovieId).Select(mg => mg.GenreName).ToList()
            }).ToList();

            return Ok(new { items, totalCount, page, pageSize, totalPages = (int)Math.Ceiling((double)totalCount / pageSize) });
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var movie = await _context.CinemaMovies.AsNoTracking().FirstOrDefaultAsync(x => x.MovieId == id);
            if (movie == null)
            {
                return NotFound(new { message = "Movie not found" });
            }

            var genreIds = await _context.CinemaMovieGenres.Where(x => x.MovieId == id).Select(x => x.GenreId).ToListAsync();
            return Ok(new { movie, genreIds });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] MovieDto dto)
        {
            var movie = new CinemaMovie
            {
                Title = dto.Title,
                TitleEn = dto.TitleEn,
                CountryId = dto.CountryId,
                DurationMins = dto.DurationMins,
                ReleaseDate = dto.ReleaseDate,
                EndDate = dto.EndDate,
                AgeRating = dto.AgeRating ?? "P",
                Status = NormalizeStatusForStorage(dto.Status) ?? "ComingSoon",
                Synopsis = dto.Synopsis,
                Director = dto.Director,
                CastMembers = dto.CastMembers,
                Language = dto.Language,
                Subtitle = dto.Subtitle,
                PosterUrl = dto.PosterUrl,
                BannerUrl = dto.BannerUrl,
                TrailerUrl = dto.TrailerUrl,
                ImdbRating = dto.ImdbRating,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.CinemaMovies.Add(movie);
            await _context.SaveChangesAsync();
            await ReplaceGenres(movie.MovieId, dto.GenreIds);

            return CreatedAtAction(nameof(GetById), new { id = movie.MovieId }, movie);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] MovieDto dto)
        {
            var movie = await _context.CinemaMovies.FindAsync(id);
            if (movie == null)
            {
                return NotFound(new { message = "Movie not found" });
            }

            movie.Title = dto.Title;
            movie.TitleEn = dto.TitleEn;
            movie.CountryId = dto.CountryId;
            movie.DurationMins = dto.DurationMins;
            movie.ReleaseDate = dto.ReleaseDate;
            movie.EndDate = dto.EndDate;
            movie.AgeRating = dto.AgeRating ?? movie.AgeRating;
            movie.Status = NormalizeStatusForStorage(dto.Status) ?? movie.Status;
            movie.Synopsis = dto.Synopsis;
            movie.Director = dto.Director;
            movie.CastMembers = dto.CastMembers;
            movie.Language = dto.Language;
            movie.Subtitle = dto.Subtitle;
            movie.PosterUrl = dto.PosterUrl;
            movie.BannerUrl = dto.BannerUrl;
            movie.TrailerUrl = dto.TrailerUrl;
            movie.ImdbRating = dto.ImdbRating;
            movie.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await ReplaceGenres(movie.MovieId, dto.GenreIds);

            return Ok(movie);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _context.CinemaMovies.FindAsync(id);
            if (movie == null)
            {
                return NotFound(new { message = "Movie not found" });
            }

            if (await _context.CinemaShowtimes.AnyAsync(x => x.MovieId == id))
            {
                return BadRequest(new { message = "Cannot delete movie because it has showtimes" });
            }

            _context.CinemaMovieGenres.RemoveRange(_context.CinemaMovieGenres.Where(x => x.MovieId == id));
            _context.CinemaMovies.Remove(movie);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private async Task ReplaceGenres(int movieId, IEnumerable<int>? genreIds)
        {
            _context.CinemaMovieGenres.RemoveRange(_context.CinemaMovieGenres.Where(x => x.MovieId == movieId));
            if (genreIds != null)
            {
                _context.CinemaMovieGenres.AddRange(genreIds.Distinct().Select(genreId => new CinemaMovieGenre { MovieId = movieId, GenreId = genreId }));
            }

            await _context.SaveChangesAsync();
        }
    }

    public class MovieDto
    {
        public string Title { get; set; } = "";
        public string? TitleEn { get; set; }
        public int? CountryId { get; set; }
        public short DurationMins { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? AgeRating { get; set; }
        public string? Status { get; set; }
        public string? Synopsis { get; set; }
        public string? Director { get; set; }
        public string? CastMembers { get; set; }
        public string? Language { get; set; }
        public string? Subtitle { get; set; }
        public string? PosterUrl { get; set; }
        public string? BannerUrl { get; set; }
        public string? TrailerUrl { get; set; }
        public decimal? ImdbRating { get; set; }
        public List<int>? GenreIds { get; set; }
    }
}
