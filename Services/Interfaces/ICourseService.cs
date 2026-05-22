using UniLMS.API.Models.DTOs.Course;

namespace UniLMS.API.Services.Interfaces;

public interface ICourseService
{
    Task<CourseResponseDto> CreateAsync(Guid adminId, CreateCourseDto dto);
    Task<CourseResponseDto> GetByIdAsync(Guid courseId);
    Task<List<CourseResponseDto>> GetAllAsync();
    Task<CourseResponseDto> UpdateAsync(Guid courseId, Guid adminId, UpdateCourseDto dto);
    Task DeleteAsync(Guid courseId, Guid adminId);
    Task<CourseMaterialResponseDto> UploadMaterialAsync(Guid courseId, Guid adminId, IFormFile file);
    Task<List<CourseMaterialResponseDto>> GetMaterialsAsync(Guid courseId);
    Task DeleteMaterialAsync(Guid materialId, Guid adminId);
}
