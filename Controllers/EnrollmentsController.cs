using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniLMS.API.Models.DTOs.Enrollment;
using UniLMS.API.Services.Interfaces;

namespace UniLMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EnrollmentsController : ControllerBase
{
    private readonly IEnrollmentService _enrollment;

    public EnrollmentsController(IEnrollmentService enrollment) => _enrollment = enrollment;

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    public async Task<IActionResult> Enroll([FromBody] EnrollStudentDto dto)
    {
        var result = await _enrollment.EnrollAsync(GetUserId(), dto);
        return Created("", result);
    }

    [HttpDelete("{courseId}")]
    public async Task<IActionResult> Unenroll(Guid courseId)
    {
        await _enrollment.UnenrollAsync(GetUserId(), courseId);
        return NoContent();
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyEnrollments()
    {
        var result = await _enrollment.GetMyEnrollmentsAsync(GetUserId());
        return Ok(result);
    }

    [HttpGet("course/{courseId}/students")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetCourseStudents(Guid courseId)
    {
        var result = await _enrollment.GetCourseStudentsAsync(courseId);
        return Ok(result);
    }
}
