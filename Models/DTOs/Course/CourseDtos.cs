using System.ComponentModel.DataAnnotations;

namespace UniLMS.API.Models.DTOs.Course;

public class CreateCourseDto
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;
}

public class UpdateCourseDto
{
    [MaxLength(200)]
    public string? Title { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }
}

public class CourseResponseDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedByAdminName { get; set; } = string.Empty;
    public int EnrolledStudentsCount { get; set; }
    public int MaterialsCount { get; set; }
}

public class CourseMaterialResponseDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public bool IsVectorized { get; set; }
    public DateTime UploadedAt { get; set; }
}
