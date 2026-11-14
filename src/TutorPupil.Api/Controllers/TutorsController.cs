using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

[ApiController]
[Route("api/[controller]")] // Маршрут будет: api/tutors
public class TutorsController : ControllerBase
{
    private readonly ITutorService _tutorService;

    // Внедряем сервис через конструктор
    public TutorsController(ITutorService tutorService)
    {
        _tutorService = tutorService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var tutors = await _tutorService.GetAllAsync();
        return Ok(tutors);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var tutor = await _tutorService.GetByIdAsync(id);
        if (tutor == null)
        {
            return NotFound($"Репетитор с ID {id} не найден");
        }
        return Ok(tutor);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTutorRequest request)
    {
        var createdTutor = await _tutorService.CreateAsync(request.Name, request.Subject, request.HourlyRate);
        // Возвращаем 201 Created со ссылкой на созданный ресурс
        return CreatedAtAction(nameof(GetById), new { id = createdTutor.Id }, createdTutor);
    }
}

// DTO специально для запроса (можно вынести в Application/DTOs)
public record CreateTutorRequest(string Name, string Subject, decimal HourlyRate);