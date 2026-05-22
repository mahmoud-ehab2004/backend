using System.ComponentModel.DataAnnotations;

namespace UniLMS.API.Models.Entities;

public class Course
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid CreatedByAdminId { get; set; }

    // Navigation
    public User CreatedByAdmin { get; set; } = null!;
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<CourseMaterial> Materials { get; set; } = new List<CourseMaterial>();
    public ICollection<ChatMessage> ChatMessages { get; set; } = new List<ChatMessage>();
}
