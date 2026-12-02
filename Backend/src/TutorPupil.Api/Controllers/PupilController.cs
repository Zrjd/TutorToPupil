using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers
{
    [ApiController]
    [Authorize(Roles = "Tutor")]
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