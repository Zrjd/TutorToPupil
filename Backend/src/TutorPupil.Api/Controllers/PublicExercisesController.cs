using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

/// <summary>Каталог общедоступных упражнений для преподавателей и учеников.</summary>
[ApiController]
[Authorize(Roles = "Tutor,Pupil")]
[Route("api/public/exercises")]
public class PublicExercisesController : ControllerBase
{
    private readonly IExerciseService _exerciseService;

    public PublicExercisesController(IExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
    }

    /// <summary>Общедоступные неархивные упражнения.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<ExerciseDto>), 200)]
    public async Task<IActionResult> Get(
        [FromQuery] string? type,
        [FromQuery] string? query)
    {
        var exercises = await _exerciseService.GetPublicAsync(type, query);
        return Ok(exercises);
    }

    /// <summary>Детали общедоступного упражнения.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ExerciseDetailDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetById(int id)
    {
        var detail = await _exerciseService.GetPublicDetailAsync(id);
        if (detail is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Упражнение не найдено",
                Detail = $"Общедоступное упражнение с ID {id} не найдено.",
                Status = 404
            });
        }

        return Ok(detail);
    }
}
