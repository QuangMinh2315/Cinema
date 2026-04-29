using BaseCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace BaseCore.Repository.EFCore
{
    public interface IUserRepository
    {
        Task<CinemaUser?> GetByIdentifierAsync(string identifier);
        Task<CinemaUser?> GetByIdAsync(int id);
        Task<List<CinemaUser>> GetAllAsync();
        Task CreateAsync(CinemaUser user);
        Task UpdateAsync(CinemaUser user);
        Task DeleteAsync(int id);
        Task<(List<CinemaUser> Users, int TotalCount)> SearchAsync(string keyword, int page, int pageSize);
    }

    public class UserRepository : IUserRepository
    {
        private readonly MySqlDbContext _context;

        public UserRepository(MySqlDbContext context)
        {
            _context = context;
        }

        public async Task<CinemaUser?> GetByIdentifierAsync(string identifier)
        {
            identifier = identifier.Trim();

            return await _context.CinemaUsers
                .FirstOrDefaultAsync(u =>
                    u.IsActive &&
                    (u.Email == identifier || (u.Phone != null && u.Phone == identifier)));
        }

        public async Task<CinemaUser?> GetByIdAsync(int id)
        {
            return await _context.CinemaUsers
                .FirstOrDefaultAsync(u => u.UserId == id);
        }

        public async Task<List<CinemaUser>> GetAllAsync()
        {
            return await _context.CinemaUsers
                .Where(u => u.IsActive)
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();
        }

        public async Task CreateAsync(CinemaUser user)
        {
            await _context.CinemaUsers.AddAsync(user);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(CinemaUser user)
        {
            _context.CinemaUsers.Update(user);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var user = await GetByIdAsync(id);
            if (user == null)
            {
                return;
            }

            user.IsActive = false;
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task<(List<CinemaUser> Users, int TotalCount)> SearchAsync(string keyword, int page, int pageSize)
        {
            var query = _context.CinemaUsers.Where(u => u.IsActive);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();
                query = query.Where(u =>
                    u.FullName.Contains(keyword) ||
                    u.Email.Contains(keyword) ||
                    (u.Phone != null && u.Phone.Contains(keyword)));
            }

            var totalCount = await query.CountAsync();

            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (users, totalCount);
        }
    }
}
