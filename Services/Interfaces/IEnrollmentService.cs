using UniLMS.API.Models.DTOs.Enrollment;

namespace UniLMS.API.Services.Interfaces;

public interface IEnrollmentService
{
    Task<EnrollmentResponseDto> EnrollAsync(Guid userId, EnrollStudentDto dto);
    Task UnenrollAsync(Guid userId, Guid courseId);
    Task<List<EnrollmentResponseDto>> GetMyEnrollmentsAsync(Guid userId);
    Task<List<CourseStudentDto>> GetCourseStudentsAsync(Guid courseId);
    Task<bool> IsEnrolledAsync(Guid userId, Guid courseId);
}
