using BaseCore.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BaseCore.Services
{
    public interface IMovieService
    {
        Task<List<CinemaMovie>> GetAll(string keyword, string? status, int page, int pageSize);
        Task<int> GetTotalCount(string? keyword, string? status);

        Task<CinemaMovie?> GetById(int id);
        Task<CinemaMovie> Create(CinemaMovie movie, List<int>? genreIds);
        Task Update(int id, CinemaMovie updatedMovie, List<int>? genreIds);
        Task DeleteAsync(int id);
        Task<List<int>> GetGenreIdsByMovieId(int id);

        Task ReplaceGenres(int movieId, List<int>? genreIds);
    }
}
