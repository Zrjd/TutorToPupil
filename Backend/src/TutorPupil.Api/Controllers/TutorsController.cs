using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

[ApiController]
[Authorize(Roles = "Tutor")]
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
    [ProducesResponseType(typeof(Application.DTO.TutorDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetById(int id)
    {
          var tutor = await _tutorService.GetByIdAsync(id);
        if (tutor == null)
        {
            return NotFound(new ProblemDetails 
            { 
                Title = "Репетитор не найден", 
                Detail = $"Репетитор с ID {id} не существует в системе.",
                Status = 404
            });
        }
        return Ok(tutor);
    }

    [HttpPost]
    [ProducesResponseType(typeof(Application.DTO.TutorDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)] // <-- Вот так мы описываем ошибку валидации!
    public async Task<IActionResult> Create([FromBody] CreateTutorRequest request)
    {
        // Если мы дошли сюда, значит FluentValidation УЖЕ проверил данные и они верны!
        // Никаких if (string.IsNullOrEmpty) писать не нужно.
        
        var createdTutor = await _tutorService.CreateAsync(request.Name, request.Subject, request.HourlyRate);
        
        return CreatedAtAction(nameof(GetById), new { id = createdTutor.Id }, createdTutor);
    }
}

// DTO специально для запроса (можно вынести в Application/DTOs)
public record CreateTutorRequest(string Name, string Subject, decimal HourlyRate);