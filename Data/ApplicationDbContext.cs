using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using EduTaskVLE.Models;

namespace EduTaskVLE.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Notes> Notes { get; set; }
        public DbSet<Homework> Homework { get; set; }
        public DbSet<Submission> Submissions { get; set; }
        public DbSet<Subject> Subjects { get; set; }
        public DbSet<Class> Classes { get; set; }
        public DbSet<ClassEnrollment> ClassEnrollments { get; set; }
        public DbSet<Announcement> Announcements { get; set; }
        public DbSet<Quiz> Quizzes { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<QuestionOption> QuestionOptions { get; set; }
        public DbSet<QuizAttempt> QuizAttempts { get; set; }
        public DbSet<QuizAnswer> QuizAnswers { get; set; }
        public DbSet<LoginHistory> LoginHistories { get; set; }
        public DbSet<SubjectAllocation> SubjectAllocations { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ── Class / Subject ─────────────────────────────────────
            builder.Entity<Class>()
                .HasOne(c => c.Subject)
                .WithMany(s => s.Classes)
                .HasForeignKey(c => c.SubjectId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            builder.Entity<Class>()
                .HasOne(c => c.Teacher)
                .WithMany()
                .HasForeignKey(c => c.TeacherId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Subject>()
                .HasOne(s => s.Teacher)
                .WithMany()
                .HasForeignKey(s => s.TeacherId)
                .OnDelete(DeleteBehavior.NoAction);

            // Same class name cannot repeat within one form
            builder.Entity<Class>()
                .HasIndex(c => new { c.FormLevel, c.ClassName })
                .IsUnique();

            // Subject names are unique in the master list
            builder.Entity<Subject>()
                .HasIndex(s => s.Name)
                .IsUnique();

            // ── Subject Allocation (Class + Subject + Teacher) ──────
            builder.Entity<SubjectAllocation>()
                .HasOne(a => a.Class)
                .WithMany(c => c.Allocations)
                .HasForeignKey(a => a.ClassId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<SubjectAllocation>()
                .HasOne(a => a.Subject)
                .WithMany(s => s.Allocations)
                .HasForeignKey(a => a.SubjectId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<SubjectAllocation>()
                .HasOne(a => a.Teacher)
                .WithMany()
                .HasForeignKey(a => a.TeacherId)
                .OnDelete(DeleteBehavior.NoAction);

            // One teacher per class-subject pair
            builder.Entity<SubjectAllocation>()
                .HasIndex(a => new { a.ClassId, a.SubjectId })
                .IsUnique();

            // ── Enrollment: a student can be in ONE class only ──────
            builder.Entity<ClassEnrollment>()
                .HasOne(e => e.Student)
                .WithMany()
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<ClassEnrollment>()
                .HasOne(e => e.Class)
                .WithMany(c => c.Enrollments)
                .HasForeignKey(e => e.ClassId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<ClassEnrollment>()
                .HasIndex(e => e.StudentId)
                .IsUnique();

            // ── Homework / Notes ────────────────────────────────────
            builder.Entity<Homework>()
                .HasOne(h => h.Class)
                .WithMany(c => c.Homeworks)
                .HasForeignKey(h => h.ClassId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            builder.Entity<Homework>()
                .HasOne(h => h.SubjectAllocation)
                .WithMany()
                .HasForeignKey(h => h.SubjectAllocationId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            builder.Entity<Notes>()
                .HasOne(n => n.Class)
                .WithMany(c => c.Notes)
                .HasForeignKey(n => n.ClassId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            builder.Entity<Notes>()
                .HasOne(n => n.SubjectAllocation)
                .WithMany()
                .HasForeignKey(n => n.SubjectAllocationId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            // ── Announcement ────────────────────────────────────────
            builder.Entity<Announcement>()
                .HasOne(a => a.PostedBy)
                .WithMany()
                .HasForeignKey(a => a.PostedById)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Announcement>()
                .HasOne(a => a.Class)
                .WithMany()
                .HasForeignKey(a => a.ClassId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            // ── Quiz ────────────────────────────────────────────────
            builder.Entity<Quiz>()
                .HasOne(q => q.CreatedBy)
                .WithMany()
                .HasForeignKey(q => q.CreatedById)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Quiz>()
                .HasOne(q => q.Class)
                .WithMany()
                .HasForeignKey(q => q.ClassId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            builder.Entity<Quiz>()
                .HasOne(q => q.Subject)
                .WithMany()
                .HasForeignKey(q => q.SubjectId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            builder.Entity<Quiz>()
                .HasOne(q => q.SubjectAllocation)
                .WithMany()
                .HasForeignKey(q => q.SubjectAllocationId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            builder.Entity<Question>()
                .HasOne(q => q.Quiz)
                .WithMany(qz => qz.Questions)
                .HasForeignKey(q => q.QuizId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<QuestionOption>()
                .HasOne(o => o.Question)
                .WithMany(q => q.Options)
                .HasForeignKey(o => o.QuestionId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<QuizAttempt>()
                .HasOne(a => a.Quiz)
                .WithMany(q => q.Attempts)
                .HasForeignKey(a => a.QuizId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<QuizAttempt>()
                .HasOne(a => a.Student)
                .WithMany()
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<QuizAnswer>()
                .HasOne(a => a.Attempt)
                .WithMany(at => at.Answers)
                .HasForeignKey(a => a.AttemptId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<QuizAnswer>()
                .HasOne(a => a.Question)
                .WithMany(q => q.Answers)
                .HasForeignKey(a => a.QuestionId)
                .OnDelete(DeleteBehavior.NoAction);

            // ── Login history ───────────────────────────────────────
            builder.Entity<LoginHistory>()
                .HasOne(l => l.User)
                .WithMany()
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}