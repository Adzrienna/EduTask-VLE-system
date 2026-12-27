using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using System.ComponentModel;
using System.Text;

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

        // ─── DASHBOARD INDEX ─────────────────────────────────────────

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
                    LastLoginAt = user.LastLoginAt,
                    IsFirstLogin = user.IsFirstLogin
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

        // ─── CHANGE ROLE ─────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(string userId, string newRole)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            if (!await _roleManager.RoleExistsAsync(newRole))
                await _roleManager.CreateAsync(new IdentityRole(newRole));

            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, newRole);

            user.Role = newRole;
            await _userManager.UpdateAsync(user);

            TempData["SuccessMessage"] = $"{user.FullName}'s role updated to {newRole}.";
            return RedirectToAction(nameof(Index));
        }

        // ─── DELETE USER ─────────────────────────────────────────────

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

            try
            {
                var result = await _userManager.DeleteAsync(user);
                if (result.Succeeded)
                    TempData["SuccessMessage"] = $"{user.FullName} has been deleted.";
                else
                    TempData["ErrorMessage"] = "Could not delete: " +
                        string.Join(", ", result.Errors.Select(e => e.Description));
            }
            catch (DbUpdateException)
            {
                TempData["ErrorMessage"] =
                    $"{user.FullName} already has records (login history, class enrolment, " +
                    "submissions or allocations), so the account cannot be deleted.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ─── LOGIN HISTORY ───────────────────────────────────────────

        public async Task<IActionResult> LoginHistory()
        {
            var history = await _context.LoginHistories
                .OrderByDescending(l => l.LoginAt)
                .ToListAsync();

            return View(history);
        }

        // ─── CREATE SINGLE USER ──────────────────────────────────────

        // GET: AdminDashboard/CreateUser
        public IActionResult CreateUser()
        {
            return View();
        }

        // POST: AdminDashboard/CreateUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(string fullName, string role)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(role))
            {
                TempData["ErrorMessage"] = "Full name and role are required.";
                return View();
            }

            // ✅ Generate email from name
            var email = GenerateEmail(fullName, role);

            // ✅ Check for duplicate email
            email = await EnsureUniqueEmail(email);

            // ✅ Generate random password
            var password = GenerateRandomPassword();

            // ✅ Create the user
            var result = await CreateUserAccount(fullName, email, password, role);

            if (result.Success)
            {
                TempData["SuccessMessage"] = $"Account created for {fullName}.";
                ViewBag.GeneratedEmail = email;
                ViewBag.GeneratedPassword = password;
                ViewBag.CreatedName = fullName;
                ViewBag.CreatedRole = role;
                return View("CreateUserResult");
            }

            TempData["ErrorMessage"] = result.ErrorMessage;
            return View();
        }

        // ─── IMPORT USERS FROM EXCEL ─────────────────────────────────

        // GET: AdminDashboard/ImportUsers
        public IActionResult ImportUsers()
        {
            return View();
        }

        // POST: AdminDashboard/ImportUsers
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportUsers(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["ErrorMessage"] = "Please upload an Excel file.";
                return View();
            }

            var extension = Path.GetExtension(file.FileName).ToLower();
            if (extension != ".xlsx")
            {
                TempData["ErrorMessage"] = "Only .xlsx files are accepted.";
                return View();
            }

            var results = new List<ImportResultViewModel>();

            // ✅ Set EPPlus license context
            ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);

            using var package = new ExcelPackage(stream);
            var worksheet = package.Workbook.Worksheets[0];
            var rowCount = worksheet.Dimension?.Rows ?? 0;

            // ✅ Start from row 2 — row 1 is header
            for (int row = 2; row <= rowCount; row++)
            {
                var fullName = worksheet.Cells[row, 1].Text.Trim();
                var role = worksheet.Cells[row, 2].Text.Trim();

                if (string.IsNullOrWhiteSpace(fullName) ||
                    string.IsNullOrWhiteSpace(role))
                    continue;

                // ✅ Validate role
                if (role != "Student" && role != "Teacher")
                {
                    results.Add(new ImportResultViewModel
                    {
                        FullName = fullName,
                        Role = role,
                        Success = false,
                        ErrorMessage = "Invalid role. Must be Student or Teacher."
                    });
                    continue;
                }

                var email = GenerateEmail(fullName, role);
                email = await EnsureUniqueEmail(email);
                var password = GenerateRandomPassword();

                var result = await CreateUserAccount(fullName, email, password, role);

                results.Add(new ImportResultViewModel
                {
                    FullName = fullName,
                    Role = role,
                    GeneratedEmail = email,
                    GeneratedPassword = password,
                    Success = result.Success,
                    ErrorMessage = result.ErrorMessage
                });
            }

            return View("ImportResults", results);
        }

        // ─── RESET PASSWORD ──────────────────────────────────────────

        // POST: AdminDashboard/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            // ✅ Generate new random password
            var newPassword = GenerateRandomPassword();

            // ✅ Remove old password and set new one
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

            if (result.Succeeded)
            {
                // ✅ Force password change on next login
                user.IsFirstLogin = true;
                await _userManager.UpdateAsync(user);

                TempData["SuccessMessage"] =
                    $"Password reset for {user.FullName}. " +
                    $"New temporary password: {newPassword}";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to reset password.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ─── DOWNLOAD CREDENTIALS AS CSV ────────────────────────────

        // POST: AdminDashboard/DownloadCredentials
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DownloadCredentials(
            string names, string emails, string passwords, string roles)
        {
            // ✅ Build CSV from posted credential arrays
            var nameList = names.Split('|');
            var emailList = emails.Split('|');
            var passwordList = passwords.Split('|');
            var roleList = roles.Split('|');

            var sb = new StringBuilder();
            sb.AppendLine("Full Name,Role,Email,Temporary Password");

            for (int i = 0; i < nameList.Length; i++)
            {
                sb.AppendLine(
                    $"{nameList[i]},{roleList[i]},{emailList[i]},{passwordList[i]}");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv", "EduTask_Credentials.csv");
        }

        // ─── PRIVATE HELPERS ─────────────────────────────────────────

        // ✅ Generate email from full name and role
        private string GenerateEmail(string fullName, string role)
        {
            var parts = fullName.Trim().Split(' ',
                StringSplitOptions.RemoveEmptyEntries);

            // First word = first name
            var firstName = parts[0].ToLower();

            // Last word = father's name
            var fatherName = parts[^1].ToLower();

            // Remove common connectors
            var connectors = new[] { "bin", "binti", "binte", "a/l", "a/p" };
            if (connectors.Contains(fatherName))
                fatherName = parts.Length > 2 ? parts[^2].ToLower() : fatherName;

            // ✅ Remove non-alphabet characters
            firstName = new string(firstName.Where(char.IsLetter).ToArray());
            fatherName = new string(fatherName.Where(char.IsLetter).ToArray());

            var domain = role == "Teacher" ? "@t.vle.com" : "@s.vle.com";
            return $"{firstName}.{fatherName}{domain}";
        }

        // ✅ Ensure email is unique — append number if duplicate
        private async Task<string> EnsureUniqueEmail(string email)
        {
            var baseEmail = email;
            var atIndex = email.IndexOf('@');
            var localPart = email[..atIndex];
            var domain = email[atIndex..];

            int counter = 2;
            while (await _userManager.FindByEmailAsync(email) != null)
            {
                email = $"{localPart}{counter}{domain}";
                counter++;
            }

            return email;
        }

        // ✅ Generate 8-character random password
        private string GenerateRandomPassword()
        {
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string lower = "abcdefghjkmnpqrstuvwxyz";
            const string digits = "23456789";
            const string special = "@#$!";

            var random = new Random();
            var password = new StringBuilder();

            // ✅ Ensure at least one of each required type
            password.Append(upper[random.Next(upper.Length)]);
            password.Append(lower[random.Next(lower.Length)]);
            password.Append(digits[random.Next(digits.Length)]);
            password.Append(special[random.Next(special.Length)]);

            // ✅ Fill remaining 4 characters randomly
            const string all = upper + lower + digits + special;
            for (int i = 0; i < 4; i++)
                password.Append(all[random.Next(all.Length)]);

            // ✅ Shuffle the password
            return new string(password.ToString()
                .OrderBy(_ => random.Next()).ToArray());
        }

        // ✅ Shared user creation logic
        private async Task<(bool Success, string ErrorMessage)> CreateUserAccount(
            string fullName, string email, string password, string role)
        {
            // ✅ Ensure role exists
            if (!await _roleManager.RoleExistsAsync(role))
                await _roleManager.CreateAsync(new IdentityRole(role));

            var user = new ApplicationUser
            {
                FullName = fullName,
                UserName = email,
                Email = email,
                Role = role,
                IsFirstLogin = true,        // ✅ Force password change on first login
                EmailConfirmed = true       // ✅ Skip email confirmation
            };

            var result = await _userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, role);
                return (true, string.Empty);
            }

            var errors = string.Join(", ",
                result.Errors.Select(e => e.Description));
            return (false, errors);
        }
    }
}