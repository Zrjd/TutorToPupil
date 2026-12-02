// src/TutorPupil.Infrastructure/Data/TutorRepository.cs
using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;
namespace TutorPupil.Infrastructure.Data
{

    // src/TutorPupil.Infrastructure/Data/PupilRepository.cs
    public class PupilRepository : IPupilService
    {
        private readonly AppDbContext _db;

        public PupilRepository(AppDbContext db) => _db = db;

        public PupilRepository()
        {
        }

        public async Task<List<PupilDto>> GetAllAsync()
        {
            return await _db.Pupils
                .Select(p => new PupilDto(p.Id, p.Name, p.Grade, p.ContactInfo))
                .ToListAsync();
        }

        public async Task<PupilDto?> GetByIdAsync(int id)
        {
            var pupil = await _db.Pupils.FindAsync(id);
            return pupil is null ? null : new PupilDto(pupil.Id, pupil.Name, pupil.Grade, pupil.ContactInfo);
        }

        public async Task<PupilDto> CreateAsync(string name, int grade, string contactInfo)
        {
            var entity = new PupilEntity { Name = name, Grade = grade, ContactInfo = contactInfo };
            _db.Pupils.Add(entity);
            await _db.SaveChangesAsync();
            return new PupilDto(entity.Id, entity.Name, entity.Grade, entity.ContactInfo);
        }
    }
}