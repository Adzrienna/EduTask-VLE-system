using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduTaskVLE.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AdminDashboardController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // GET: AdminDashboard
        public async Task<IActionResult> Index()
        {
            var admin = await _userManager.GetUserAsync(User);
            var allUsers = _userManager.Users.ToList();

            var userWithRoles = new List<UserWithRoleViewModel>();

            foreach (var user in allUsers)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userWithRoles.Add(new UserWithRoleViewModel
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? string.Empty,
                    Role = roles.FirstOrDefault() ?? "No Role",
                    LastLoginAt = user.LastLoginAt
                });
            }

            var viewModel = new AdminDashboardViewModel
            {
                FullName = admin!.FullName,
                TotalStudents = userWithRoles.Count(u => u.Role == "Student"),
                TotalTeachers = userWithRoles.Count(u => u.Role == "Teacher"),
                TotalHomework = _context.Homework.Count(),
                TotalNotes = _context.Notes.Count(),
                Users = userWithRoles
            };

            return View(viewModel);
        }

        // POST: AdminDashboard/ChangeRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(string userId, string newRole)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            //  Create role if it doesn't exist
            if (!await _roleManager.RoleExistsAsync(newRole))
                await _roleManager.CreateAsync(new IdentityRole(newRole));

            // Remove all current roles
            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);

            //  Assign new role
            await _userManager.AddToRoleAsync(user, newRole);

            // Update Role column
            user.Role = newRole;
            await _userManager.UpdateAsync(user);

            TempData["SuccessMessage"] = $"{user.FullName}'s role updated to {newRole}.";
            return RedirectToAction(nameof(Index));
        }

        // GET: AdminDashboard/DeleteUser
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var roles = await _userManager.GetRolesAsync(user);

            ViewBag.UserId = user.Id;
            ViewBag.FullName = user.FullName;
            ViewBag.Email = user.Email;
            ViewBag.Role = roles.FirstOrDefault() ?? "No Role";

            return View();
        }

        // POST: AdminDashboard/DeleteUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string userId, string confirm)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var currentAdmin = await _userManager.GetUserAsync(User);
            if (user.Id == currentAdmin!.Id)
            {
                TempData["ErrorMessage"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Index));
            }

            await _userManager.DeleteAsync(user);
            TempData["SuccessMessage"] = $"{user.FullName} has been deleted.";
            return RedirectToAction(nameof(Index));
        }
        // GET: AdminDashboard/LoginHistory
        public async Task<IActionResult> LoginHistory()
        {
            var history = await _context.LoginHistories
                .OrderByDescending(l => l.LoginAt)
                .ToListAsync();

            return View(history);
        }
    }
}