using EduTaskVLE.Models;
using Microsoft.EntityFrameworkCore;

namespace EduTaskVLE.Data
{
    public static class TeacherQueries
    {
        // All class + subject pairs allocated to this teacher
        public static Task<List<SubjectAllocation>> ForTeacher(
            ApplicationDbContext db, string teacherId)
        {
            return db.SubjectAllocations
                .Where(a => a.TeacherId == teacherId)
                .Include(a => a.Class)
                .Include(a => a.Subject)
                .OrderBy(a => a.Class!.FormLevel)
                .ThenBy(a => a.Class!.ClassName)
                .ThenBy(a => a.Subject!.Name)
                .ToListAsync();
        }

        // Returns the allocation only if it belongs to this teacher
        public static Task<SubjectAllocation?> FindOwned(
            ApplicationDbContext db, int? allocationId, string teacherId)
        {
            if (!allocationId.HasValue)
                return Task.FromResult<SubjectAllocation?>(null);

            return db.SubjectAllocations.FirstOrDefaultAsync(
                a => a.Id == allocationId.Value && a.TeacherId == teacherId);
        }
    }
}