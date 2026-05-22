using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniLMS.API.Models.DTOs.Course;
using UniLMS.API.Services.Interfaces;

namespace UniLMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _course;

    public CoursesController(ICourseService course) => _course = course;

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateCourseDto dto)
    {
        var result = await _course.CreateAsync(GetUserId(), dto);
        return Created($"api/courses/{result.Id}", result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var result = await _course.GetAllAsync();
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _course.GetByIdAsync(id);
        return Ok(result);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCourseDto dto)
    {
        var result = await _course.UpdateAsync(id, GetUserId(), dto);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _course.DeleteAsync(id, GetUserId());
        return NoContent();
    }

    // ── Materials ──

    [HttpPost("{courseId}/materials")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UploadMaterial(Guid courseId, IFormFile file)
    {
        var result = await _course.UploadMaterialAsync(courseId, GetUserId(), file);
        return Created("", result);
    }

    [HttpGet("{courseId}/materials")]
    public async Task<IActionResult> GetMaterials(Guid courseId)
    {
        var result = await _course.GetMaterialsAsync(courseId);
        return Ok(result);
    }

    [HttpDelete("materials/{materialId}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteMaterial(Guid materialId)
    {
        await _course.DeleteMaterialAsync(materialId, GetUserId());
        return NoContent();
    }
}
