using System.ComponentModel.DataAnnotations;

namespace UniLMS.API.Models.Entities;

public class Enrollment
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public Guid CourseId { get; set; }

    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public User User { get; set; } = null!;
    public Course Course { get; set; } = null!;
}
