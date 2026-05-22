using Microsoft.EntityFrameworkCore;
using UniLMS.API.Data;
using UniLMS.API.Models.DTOs.Enrollment;
using UniLMS.API.Models.Entities;
using UniLMS.API.Services.Interfaces;

namespace UniLMS.API.Services.Implementations;

public class EnrollmentService : IEnrollmentService
{
    private readonly AppDbContext _db;

    public EnrollmentService(AppDbContext db) => _db = db;

    public async Task<EnrollmentResponseDto> EnrollAsync(Guid userId, EnrollStudentDto dto)
    {
        var course = await _db.Courses.FindAsync(dto.CourseId)
            ?? throw new KeyNotFoundException("Course not found.");

        var alreadyEnrolled = await _db.Enrollments
            .AnyAsync(e => e.UserId == userId && e.CourseId == dto.CourseId);

        if (alreadyEnrolled)
            throw new InvalidOperationException("Already enrolled in this course.");

        var enrollment = new Enrollment
        {
            UserId = userId,
            CourseId = dto.CourseId
        };

        _db.Enrollments.Add(enrollment);
        await _db.SaveChangesAsync();

        return new EnrollmentResponseDto
        {
            Id = enrollment.Id,
            CourseId = course.Id,
            CourseTitle = course.Title,
            EnrolledAt = enrollment.EnrolledAt
        };
    }

    public async Task UnenrollAsync(Guid userId, Guid courseId)
    {
        var enrollment = await _db.Enrollments
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId)
            ?? throw new KeyNotFoundException("Enrollment not found.");

        _db.Enrollments.Remove(enrollment);
        await _db.SaveChangesAsync();
    }

    public async Task<List<EnrollmentResponseDto>> GetMyEnrollmentsAsync(Guid userId)
    {
        return await _db.Enrollments
            .Include(e => e.Course)
            .Where(e => e.UserId == userId)
            .Select(e => new EnrollmentResponseDto
            {
                Id = e.Id,
                CourseId = e.CourseId,
                CourseTitle = e.Course.Title,
                EnrolledAt = e.EnrolledAt
            })
            .ToListAsync();
    }

    public async Task<List<CourseStudentDto>> GetCourseStudentsAsync(Guid courseId)
    {
        return await _db.Enrollments
            .Include(e => e.User)
            .Where(e => e.CourseId == courseId)
            .Select(e => new CourseStudentDto
            {
                UserId = e.UserId,
                Name = e.User.Name,
                Email = e.User.Email,
                EnrolledAt = e.EnrolledAt
            })
            .ToListAsync();
    }

    public async Task<bool> IsEnrolledAsync(Guid userId, Guid courseId)
    {
        return await _db.Enrollments
            .AnyAsync(e => e.UserId == userId && e.CourseId == courseId);
    }
}
