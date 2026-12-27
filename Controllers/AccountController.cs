using EduTaskVLE.Data;
using EduTaskVLE.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EduTaskVLE.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _context = context;
        }

        // ─── LOGIN ────────────────────────────────────────────────────

        // GET: Account/Login
        public IActionResult Login()
        {
            // ✅ If already logged in, redirect to dashboard
            if (User.Identity!.IsAuthenticated)
            {
                if (User.IsInRole("Admin"))
                    return RedirectToAction("Index", "AdminDashboard");
                else if (User.IsInRole("Teacher"))
                    return RedirectToAction("Index", "TeacherDashboard");
                else
                    return RedirectToAction("Index", "StudentDashboard");
            }
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var result = await _signInManager.PasswordSignInAsync(
                    model.Email,
                    model.Password,
                    model.RememberMe,
                    lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    var loggedInUser = await _userManager.FindByEmailAsync(model.Email);

                    if (loggedInUser != null)
                    {
                        // ✅ Update last login time
                        loggedInUser.LastLoginAt = DateTime.Now;
                        await _userManager.UpdateAsync(loggedInUser);

                        // ✅ Get roles
                        var roles = await _userManager.GetRolesAsync(loggedInUser);

                        // ✅ Record login history
                        _context.LoginHistories.Add(new LoginHistory
                        {
                            UserId = loggedInUser.Id,
                            FullName = loggedInUser.FullName,
                            Email = loggedInUser.Email ?? string.Empty,
                            Role = roles.FirstOrDefault() ?? "No Role",
                            LoginAt = DateTime.Now
                        });
                        await _context.SaveChangesAsync();

                        // ✅ Check if first login — force password change
                        if (loggedInUser.IsFirstLogin)
                            return RedirectToAction("ChangePassword", "Account");

                        // ✅ Redirect based on role
                        if (roles.Contains("Admin"))
                            return RedirectToAction("Index", "AdminDashboard");
                        else if (roles.Contains("Teacher"))
                            return RedirectToAction("Index", "TeacherDashboard");
                        else
                            return RedirectToAction("Index", "StudentDashboard");
                    }
                }

                ModelState.AddModelError(string.Empty,
                    "❌ Invalid email or password. Please try again.");
            }
            else
            {
                ModelState.AddModelError(string.Empty,
                    "⚠️ Please enter both email and password.");
            }

            return View(model);
        }

        // ─── CHANGE PASSWORD (First Login) ───────────────────────────

        // GET: Account/ChangePassword
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        // POST: Account/ChangePassword
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                    return RedirectToAction("Login");

                // ✅ Change password using Identity
                var result = await _userManager.ChangePasswordAsync(
                    user,
                    model.OldPassword,
                    model.NewPassword);

                if (result.Succeeded)
                {
                    // ✅ Mark first login as done
                    user.IsFirstLogin = false;
                    await _userManager.UpdateAsync(user);

                    // ✅ Refresh sign-in so session stays valid
                    await _signInManager.RefreshSignInAsync(user);

                    TempData["SuccessMessage"] = "✅ Password changed successfully. Welcome to EduTask!";

                    // ✅ Redirect to correct dashboard
                    var roles = await _userManager.GetRolesAsync(user);
                    if (roles.Contains("Admin"))
                        return RedirectToAction("Index", "AdminDashboard");
                    else if (roles.Contains("Teacher"))
                        return RedirectToAction("Index", "TeacherDashboard");
                    else
                        return RedirectToAction("Index", "StudentDashboard");
                }

                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // ─── REGISTER (Disabled — kept for reference only) ───────────

        // GET: Account/Register
        // ✅ Register is now handled by Admin only
        // This page shows a notice instead of a form
        public IActionResult Register()
        {
            return View();
        }

        // ─── LOGOUT ──────────────────────────────────────────────────

        // POST: Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }

        // GET: Account/AccessDenied
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}