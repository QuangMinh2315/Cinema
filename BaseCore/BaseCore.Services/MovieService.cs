using BaseCore.Entities;
using BaseCore.Repository;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BaseCore.Services
{
    public class MovieService : IMovieService // Đổi tên từ IProductService cho đúng ngữ cảnh Movie
    {
        private readonly MySqlDbContext _context;

        public MovieService(MySqlDbContext context)
        {
            _context = context;
        }

        public async Task<List<CinemaMovie>> GetAll(string? keyword, string? status, int page, int pageSize)
        {
            var query = _context.CinemaMovies.AsNoTracking();

            // Lọc theo từ khóa (Tiếng Việt hoặc Tiếng Anh)
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(x => x.Title.Contains(keyword) || 
                                        (x.TitleEn != null && x.TitleEn.Contains(keyword)));
            }

            // Lọc theo trạng thái phim (NowShowing, ComingSoon...)
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(x => x.Status == status);
            }

            return await query
                .OrderByDescending(x => x.ReleaseDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<int> GetTotalCount(string? keyword, string? status)
        {
            var query = _context.CinemaMovies.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(x => x.Title.Contains(keyword) || 
                                        (x.TitleEn != null && x.TitleEn.Contains(keyword)));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(x => x.Status == status);
            }

            return await query.CountAsync();
        }

        public async Task<CinemaMovie?> GetById(int id)
        {
            return await _context.CinemaMovies
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.MovieId == id);
        }

        public async Task<List<int>> GetGenreIdsByMovieId(int id)
        {
            return await _context.CinemaMovieGenres
                .Where(x => x.MovieId == id)
                .Select(x => x.GenreId)
                .ToListAsync();
        }

        public async Task<CinemaMovie> Create(CinemaMovie movie, List<int>? genreIds)
        {
            movie.CreatedAt = DateTime.UtcNow;
            movie.UpdatedAt = DateTime.UtcNow;

            _context.CinemaMovies.Add(movie);
            await _context.SaveChangesAsync();

            if (genreIds != null && genreIds.Any())
            {
                await ReplaceGenres(movie.MovieId, genreIds);
            }

            return movie;
        }

        public async Task Update(int id, CinemaMovie updatedMovie, List<int>? genreIds)
        {
            var movie = await _context.CinemaMovies.FindAsync(id);
            if (movie == null) throw new Exception("Movie not found");

            // Cập nhật thông tin phim
            movie.Title = updatedMovie.Title;
            movie.TitleEn = updatedMovie.TitleEn;
            movie.CountryId = updatedMovie.CountryId;
            movie.DurationMins = updatedMovie.DurationMins;
            movie.ReleaseDate = updatedMovie.ReleaseDate;
            movie.EndDate = updatedMovie.EndDate;
            movie.AgeRating = updatedMovie.AgeRating;
            movie.Status = updatedMovie.Status;
            movie.Synopsis = updatedMovie.Synopsis;
            movie.Director = updatedMovie.Director;
            movie.CastMembers = updatedMovie.CastMembers;
            movie.Language = updatedMovie.Language;
            movie.Subtitle = updatedMovie.Subtitle;
            movie.PosterUrl = updatedMovie.PosterUrl;
            movie.BannerUrl = updatedMovie.BannerUrl;
            movie.TrailerUrl = updatedMovie.TrailerUrl;
            movie.ImdbRating = updatedMovie.ImdbRating;
            movie.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            
            // Cập nhật thể loại
            await ReplaceGenres(id, genreIds);
        }

        public async Task DeleteAsync(int id)
        {
            var movie = await _context.CinemaMovies.FindAsync(id);
            if (movie != null)
            {
                // Xóa các liên kết thể loại trước khi xóa phim (tránh lỗi khóa ngoại)
                var genres = _context.CinemaMovieGenres.Where(x => x.MovieId == id);
                _context.CinemaMovieGenres.RemoveRange(genres);

                _context.CinemaMovies.Remove(movie);
                await _context.SaveChangesAsync();
            }
        }

        public async Task ReplaceGenres(int movieId, List<int>? genreIds)
        {
            // Xóa cũ
            var existingGenres = _context.CinemaMovieGenres.Where(x => x.MovieId == movieId);
            _context.CinemaMovieGenres.RemoveRange(existingGenres);

            // Thêm mới
            if (genreIds != null && genreIds.Any())
            {
                var newGenres = genreIds.Distinct().Select(gid => new CinemaMovieGenre
                {
                    MovieId = movieId,
                    GenreId = gid
                });
                await _context.CinemaMovieGenres.AddRangeAsync(newGenres);
            }

            await _context.SaveChangesAsync();
        }
    }
}