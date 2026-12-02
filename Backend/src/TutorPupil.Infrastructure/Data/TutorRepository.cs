// src/TutorPupil.Infrastructure/Data/TutorRepository.cs
using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;
namespace TutorPupil.Infrastructure.Data
{
    public class TutorRepository : ITutorService
    {
        private readonly AppDbContext _db;

        public TutorRepository(AppDbContext db) => _db = db;

        public async Task<List<TutorDto>> GetAllAsync()
        {
            return await _db.Tutors
                .Select(t => new TutorDto(t.Id, t.Name, t.Subject, t.HourlyRate))
                .ToListAsync();
        }

        public async Task<TutorDto?> GetByIdAsync(int id)
        {
            var tutor = await _db.Tutors.FindAsync(id);
            return tutor is null ? null : new TutorDto(tutor.Id, tutor.Name, tutor.Subject, tutor.HourlyRate);
        }

        public async Task<TutorDto> CreateAsync(string name, string subject, decimal hourlyRate)
        {
            var entity = new TutorEntity { Name = name, Subject = subject, HourlyRate = hourlyRate };
            _db.Tutors.Add(entity);
            await _db.SaveChangesAsync();
            return new TutorDto(entity.Id, entity.Name, entity.Subject, entity.HourlyRate);
        }
    }
}