using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface IUserService
    {
        Task<List<UserDto>> GetAllAsync();
        Task<UserDto?> GetByIdAsync(int id);
        Task<UserDto> CreateAsync(string userName, string? email, string? fullName, string role);
    }
}