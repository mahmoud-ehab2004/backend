using System.ComponentModel.DataAnnotations;

namespace UniLMS.API.Models.DTOs.Enrollment;

public class EnrollStudentDto
{
    [Required]
    public Guid CourseId { get; set; }
}

public class EnrollmentResponseDto
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public DateTime EnrolledAt { get; set; }
}

public class CourseStudentDto
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime EnrolledAt { get; set; }
}
