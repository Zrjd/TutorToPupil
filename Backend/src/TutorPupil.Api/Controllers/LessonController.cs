using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers
{
    [ApiController]
    [Authorize(Roles = "Tutor")]
    [Route("api/[controller]")]
    public class LessonController : ControllerBase
    {
        ILessonService _service;
        public LessonController(ILessonService service)
        {
            this._service = service;
        }


        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var tutors = await _service.GetAllAsync();
            return Ok(tutors);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ScheduleLessonRequest req)
        {
            var created = await _service.ScheduleAsync(req.TutorId, req.PupilId, req.ScheduledAt, req.DurationMinutes);
            return Created($"/api/lessons/{created.Id}", created);
        }
    
    }
}