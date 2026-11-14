using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers
{
    [ApiController]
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

    [ApiController]
    [Route("api/[controller]")]
    public class PupilController : ControllerBase
    {
        IPupilService _service;

        public PupilController(IPupilService service)
        {
            _service = service;
        }
                [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var pupils = await _service.GetAllAsync();
            return Ok(pupils);
        }

         [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreatePupilRequest req)
        {
            var created = await _service.CreateAsync(req.Name, req.Grade, req.ContactInfo);
            return Created($"/api/lessons/{created.Id}", created);
        }

    }
}