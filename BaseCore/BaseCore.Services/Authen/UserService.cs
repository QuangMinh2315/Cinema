using BaseCore.Common;
using BaseCore.Entities;
using BaseCore.Repository.EFCore;

namespace BaseCore.Services.Authen
{
    public interface IUserService
    {
        Task<CinemaUser?> Authenticate(string username, string password);
        Task<List<CinemaUser>> GetAll();
        Task<CinemaUser?> GetById(int id);
        Task<CinemaUser> Create(CinemaUser user, string password);
        Task Update(CinemaUser user, string? password);
        Task Delete(int id);
        Task<(List<CinemaUser> Users, int TotalCount)> Search(string keyword, int page, int pageSize);
    }

    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;

        public UserService(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<CinemaUser?> Authenticate(string? username, string? password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                return null;
            }

            var user = await _userRepository.GetByIdentifierAsync(username);
            if (user == null)
            {
                return null;
            }

            if (!TokenHelper.IsValidStoredPassword(password, user.PasswordHash))
            {
                return null;
            }

            user.UpdatedAt = DateTime.UtcNow;
            await _userRepository.UpdateAsync(user);
            return user;
        }

        public async Task<List<CinemaUser>> GetAll()
        {
            return await _userRepository.GetAllAsync();
        }

        public async Task<CinemaUser?> GetById(int id)
        {
            return await _userRepository.GetByIdAsync(id);
        }

        public async Task<CinemaUser> Create(CinemaUser user, string password)
        {
            user.RoleId = user.RoleId == 0 ? (byte)1 : user.RoleId;
            user.PasswordHash = TokenHelper.HashPasswordForStorage(password);
            user.IsActive = true;
            user.CreatedAt = DateTime.UtcNow;
            user.UpdatedAt = DateTime.UtcNow;

            await _userRepository.CreateAsync(user);
            return user;
        }

        public async Task Update(CinemaUser user, string? password)
        {
            if (!string.IsNullOrWhiteSpace(password))
            {
                user.PasswordHash = TokenHelper.HashPasswordForStorage(password);
            }

            user.UpdatedAt = DateTime.UtcNow;
            await _userRepository.UpdateAsync(user);
        }

        public async Task Delete(int id)
        {
            await _userRepository.DeleteAsync(id);
        }

        public async Task<(List<CinemaUser> Users, int TotalCount)> Search(string keyword, int page, int pageSize)
        {
            return await _userRepository.SearchAsync(keyword, page, pageSize);
        }
    }
}
