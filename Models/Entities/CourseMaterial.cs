using System.ComponentModel.DataAnnotations;

namespace UniLMS.API.Models.Entities;

public class CourseMaterial
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CourseId { get; set; }

    [Required, MaxLength(300)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    public string FileUrl { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    public string FileHash { get; set; } = string.Empty; // SHA-256

    public long FileSize { get; set; }

    public string ContentType { get; set; } = string.Empty;

    public bool IsVectorized { get; set; } = false; // Tracks if AI service processed it

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Course Course { get; set; } = null!;
}
