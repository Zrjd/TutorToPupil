using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class UserRepository : IUserService
    {
        private readonly AppDbContext _db;

        public UserRepository(AppDbContext db) => _db = db;

        public UserRepository()
        {
        }

        public async Task<List<UserDto>> GetAllAsync()
        {
            return await _db.Users
                .AsNoTracking()
                .Select(u => new UserDto(
                    u.Id, u.UserName, u.Email, u.FullName, u.Role))
                .ToListAsync();
        }

        public async Task<UserDto?> GetByIdAsync(int id)
        {
            var u = await _db.Users.FindAsync(id);
            return u is null ? null : new UserDto(
                u.Id, u.UserName, u.Email, u.FullName, u.Role);
        }

        public async Task<UserDto> CreateAsync(string userName, string? email, string? fullName, string role)
        {
            var entity = new UserEntity
            {
                UserName = userName,
                Email = email,
                FullName = fullName,
                Role = role
            };
            _db.Users.Add(entity);
            await _db.SaveChangesAsync();
            return new UserDto(
                entity.Id, entity.UserName, entity.Email, entity.FullName, entity.Role);
        }
    }
}