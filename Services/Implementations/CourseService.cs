using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using UniLMS.API.Data;
using UniLMS.API.Models.DTOs.Course;
using UniLMS.API.Models.Entities;
using UniLMS.API.Services.Interfaces;

namespace UniLMS.API.Services.Implementations;

public class CourseService : ICourseService
{
    private readonly AppDbContext _db;
    private readonly IFileStorageService _fileStorage;
    private readonly HttpClient _aiClient;
    private readonly IConfiguration _config;

    public CourseService(AppDbContext db, IFileStorageService fileStorage,
        IHttpClientFactory httpFactory, IConfiguration config)
    {
        _db = db;
        _fileStorage = fileStorage;
        _aiClient = httpFactory.CreateClient("AiService");
        _config = config;
    }

    public async Task<CourseResponseDto> CreateAsync(Guid adminId, CreateCourseDto dto)
    {
        var course = new Course
        {
            Title = dto.Title,
            Description = dto.Description,
            CreatedByAdminId = adminId
        };

        _db.Courses.Add(course);
        await _db.SaveChangesAsync();

        return await MapToResponseDto(course.Id);
    }

    public async Task<CourseResponseDto> GetByIdAsync(Guid courseId)
    {
        return await MapToResponseDto(courseId);
    }

    public async Task<List<CourseResponseDto>> GetAllAsync()
    {
        return await _db.Courses
            .Include(c => c.CreatedByAdmin)
            .Include(c => c.Enrollments)
            .Include(c => c.Materials)
            .Select(c => new CourseResponseDto
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                CreatedAt = c.CreatedAt,
                CreatedByAdminName = c.CreatedByAdmin.Name,
                EnrolledStudentsCount = c.Enrollments.Count,
                MaterialsCount = c.Materials.Count
            })
            .ToListAsync();
    }

    public async Task<CourseResponseDto> UpdateAsync(Guid courseId, Guid adminId, UpdateCourseDto dto)
    {
        var course = await _db.Courses.FindAsync(courseId)
            ?? throw new KeyNotFoundException("Course not found.");

        if (course.CreatedByAdminId != adminId)
            throw new UnauthorizedAccessException("Only the course creator can update it.");

        if (dto.Title != null) course.Title = dto.Title;
        if (dto.Description != null) course.Description = dto.Description;

        await _db.SaveChangesAsync();
        return await MapToResponseDto(courseId);
    }

    public async Task DeleteAsync(Guid courseId, Guid adminId)
    {
        var course = await _db.Courses.FindAsync(courseId)
            ?? throw new KeyNotFoundException("Course not found.");

        if (course.CreatedByAdminId != adminId)
            throw new UnauthorizedAccessException("Only the course creator can delete it.");

        _db.Courses.Remove(course);
        await _db.SaveChangesAsync();
    }

    public async Task<CourseMaterialResponseDto> UploadMaterialAsync(
        Guid courseId, Guid adminId, IFormFile file)
    {
        var course = await _db.Courses.FindAsync(courseId)
            ?? throw new KeyNotFoundException("Course not found.");

        if (course.CreatedByAdminId != adminId)
            throw new UnauthorizedAccessException("Only the course creator can upload materials.");

        // Compute file hash for deduplication
        using var stream = file.OpenReadStream();
        var hashBytes = await SHA256.HashDataAsync(stream);
        var fileHash = Convert.ToHexString(hashBytes).ToLower();

        // Check for duplicate
        var exists = await _db.CourseMaterials
            .AnyAsync(m => m.CourseId == courseId && m.FileHash == fileHash);

        if (exists)
            throw new InvalidOperationException("This file has already been uploaded to this course.");

        // Upload to Supabase Storage
        var (url, _) = await _fileStorage.UploadAsync(
            file, "course-materials", $"{courseId}/{Guid.NewGuid()}_{file.FileName}");

        var material = new CourseMaterial
        {
            CourseId = courseId,
            FileName = file.FileName,
            FileUrl = url,
            FileHash = fileHash,
            FileSize = file.Length,
            ContentType = file.ContentType
        };

        _db.CourseMaterials.Add(material);
        await _db.SaveChangesAsync();

        // Notify AI service to vectorize (fire-and-forget)
        _ = Task.Run(async () =>
        {
            try
            {
                var response = await _aiClient.PostAsJsonAsync("/ingest", new
                {
                    material_id = material.Id,
                    course_id = courseId,
                    file_url = url,
                    file_name = file.FileName
                });

                if (response.IsSuccessStatusCode)
                {
                    material.IsVectorized = true;
                    await _db.SaveChangesAsync();
                }
            }
            catch { /* Log error - vectorization can be retried */ }
        });

        return MapMaterialToDto(material);
    }

    public async Task<List<CourseMaterialResponseDto>> GetMaterialsAsync(Guid courseId)
    {
        return await _db.CourseMaterials
            .Where(m => m.CourseId == courseId)
            .OrderByDescending(m => m.UploadedAt)
            .Select(m => new CourseMaterialResponseDto
            {
                Id = m.Id,
                FileName = m.FileName,
                FileUrl = m.FileUrl,
                FileSize = m.FileSize,
                ContentType = m.ContentType,
                IsVectorized = m.IsVectorized,
                UploadedAt = m.UploadedAt
            })
            .ToListAsync();
    }

    public async Task DeleteMaterialAsync(Guid materialId, Guid adminId)
    {
        var material = await _db.CourseMaterials
            .Include(m => m.Course)
            .FirstOrDefaultAsync(m => m.Id == materialId)
            ?? throw new KeyNotFoundException("Material not found.");

        if (material.Course.CreatedByAdminId != adminId)
            throw new UnauthorizedAccessException("Only the course creator can delete materials.");

        await _fileStorage.DeleteAsync(material.FileUrl, "course-materials");
        _db.CourseMaterials.Remove(material);
        await _db.SaveChangesAsync();
    }

    private async Task<CourseResponseDto> MapToResponseDto(Guid courseId)
    {
        return await _db.Courses
            .Include(c => c.CreatedByAdmin)
            .Include(c => c.Enrollments)
            .Include(c => c.Materials)
            .Where(c => c.Id == courseId)
            .Select(c => new CourseResponseDto
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                CreatedAt = c.CreatedAt,
                CreatedByAdminName = c.CreatedByAdmin.Name,
                EnrolledStudentsCount = c.Enrollments.Count,
                MaterialsCount = c.Materials.Count
            })
            .FirstOrDefaultAsync()
            ?? throw new KeyNotFoundException("Course not found.");
    }

    private static CourseMaterialResponseDto MapMaterialToDto(CourseMaterial m) => new()
    {
        Id = m.Id,
        FileName = m.FileName,
        FileUrl = m.FileUrl,
        FileSize = m.FileSize,
        ContentType = m.ContentType,
        IsVectorized = m.IsVectorized,
        UploadedAt = m.UploadedAt
    };
}
