using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduTaskVLE.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SubjectController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SubjectController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var subjects = await _context.Subjects
                .Include(s => s.Allocations)
                .OrderBy(s => s.Name)
                .ToListAsync();
            return View(subjects);
        }

        public async Task<IActionResult> Create()
        {
            await LoadAvailable();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(List<string>? selected, string? other)
        {
            var names = new List<string>(selected ?? new List<string>());
            if (!string.IsNullOrWhiteSpace(other)) names.Add(other);

            names = names
                .Select(n => n.Trim())
                .Where(n => n.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!names.Any())
            {
                TempData["ErrorMessage"] = "Tick at least one subject or type a new one.";
                await LoadAvailable();
                return View();
            }

            var existing = (await _context.Subjects.Select(s => s.Name).ToListAsync())
                .Select(n => n.ToLower())
                .ToHashSet();

            int added = 0;
            var skipped = new List<string>();

            foreach (var name in names)
            {
                if (name.Length > 100 || existing.Contains(name.ToLower()))
                {
                    skipped.Add(name);
                    continue;
                }
                _context.Subjects.Add(new Subject { Name = name });
                existing.Add(name.ToLower());
                added++;
            }

            await _context.SaveChangesAsync();

            var message = $"{added} subject(s) added.";
            if (skipped.Any())
                message += " Skipped (already exists or too long): " + string.Join(", ", skipped);

            TempData["SuccessMessage"] = message;
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var subject = await _context.Subjects.FindAsync(id);
            if (subject == null) return NotFound();
            return View(subject);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string? name, string? description)
        {
            var subject = await _context.Subjects.FindAsync(id);
            if (subject == null) return NotFound();

            name = name?.Trim();
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            {
                TempData["ErrorMessage"] = "Subject name is required (max 100 characters).";
                return View(subject);
            }

            var duplicate = await _context.Subjects
                .AnyAsync(s => s.Id != id && s.Name.ToLower() == name.ToLower());
            if (duplicate)
            {
                TempData["ErrorMessage"] = $"'{name}' already exists.";
                return View(subject);
            }

            subject.Name = name;
            subject.Description = description?.Trim() ?? string.Empty;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Subject updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var subject = await _context.Subjects
                .Include(s => s.Allocations)
                .FirstOrDefaultAsync(s => s.Id == id);
            if (subject == null) return NotFound();

            if (subject.Allocations.Any())
            {
                TempData["ErrorMessage"] =
                    $"'{subject.Name}' is allocated to {subject.Allocations.Count} class(es). " +
                    "Remove those allocations first.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.Subjects.Remove(subject);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"'{subject.Name}' deleted.";
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] = $"'{subject.Name}' is still used by other records (e.g. quizzes).";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task LoadAvailable()
        {
            var existing = await _context.Subjects.Select(s => s.Name).ToListAsync();
            ViewBag.Available = SchoolOptions.CommonSubjects
                .Where(n => !existing.Contains(n, StringComparer.OrdinalIgnoreCase))
                .ToList();
            ViewBag.AddedCount = existing.Count;
        }
    }
}