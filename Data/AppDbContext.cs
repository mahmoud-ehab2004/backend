using Microsoft.EntityFrameworkCore;
using UniLMS.API.Models.Entities;

namespace UniLMS.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<CourseMaterial> CourseMaterials => Set<CourseMaterial>();
    public DbSet<OtpToken> OtpTokens => Set<OtpToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── User ──
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
        });

        // ── Course ──
        modelBuilder.Entity<Course>(e =>
        {
            e.HasOne(c => c.CreatedByAdmin)
             .WithMany()
             .HasForeignKey(c => c.CreatedByAdminId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Enrollment (Many-to-Many: User <-> Course) ──
        modelBuilder.Entity<Enrollment>(e =>
        {
            e.HasIndex(en => new { en.UserId, en.CourseId }).IsUnique();

            e.HasOne(en => en.User)
             .WithMany(u => u.Enrollments)
             .HasForeignKey(en => en.UserId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(en => en.Course)
             .WithMany(c => c.Enrollments)
             .HasForeignKey(en => en.CourseId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── ChatMessage ──
        modelBuilder.Entity<ChatMessage>(e =>
        {
            e.HasIndex(m => new { m.UserId, m.CourseId, m.Timestamp });

            e.HasOne(m => m.User)
             .WithMany(u => u.ChatMessages)
             .HasForeignKey(m => m.UserId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(m => m.Course)
             .WithMany(c => c.ChatMessages)
             .HasForeignKey(m => m.CourseId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── CourseMaterial ──
        modelBuilder.Entity<CourseMaterial>(e =>
        {
            e.HasIndex(m => m.FileHash);
            e.HasIndex(m => new { m.CourseId, m.FileHash }).IsUnique();

            e.HasOne(m => m.Course)
             .WithMany(c => c.Materials)
             .HasForeignKey(m => m.CourseId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── OtpToken ──
        modelBuilder.Entity<OtpToken>(e =>
        {
            e.HasIndex(o => new { o.Email, o.OtpCode });
        });
    }
}
