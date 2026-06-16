using EduTaskVLE.Data;
using EduTaskVLE.Models;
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

        // GET: Account/Register
        public IActionResult Register()
        {
            return View();
        }
        // Self-registration assigns Student role automatically
        // No one can manually select Teacher or Admin during registration
        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                string defaultRole = "Student";

                if (!await _roleManager.RoleExistsAsync(defaultRole))
                    await _roleManager.CreateAsync(new IdentityRole(defaultRole));

                var user = new ApplicationUser
                {
                    FullName = model.FullName,
                    UserName = model.Email,
                    Email = model.Email,
                    Role = defaultRole
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, defaultRole); //assign role
                    TempData["SuccessMessage"] = $"Welcome, {model.FullName}! Your account has been created successfully.";
                    return RedirectToAction("Login", "Account");
                }

                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // GET: Account/Login
        public IActionResult Login()
        {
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
                        //  Update last login time
                        loggedInUser.LastLoginAt = DateTime.Now;
                        await _userManager.UpdateAsync(loggedInUser);

                        // Get roles first — used for both history and redirect
                        var roles = await _userManager.GetRolesAsync(loggedInUser);

                        //  Record login history
                        _context.LoginHistories.Add(new LoginHistory
                        {
                            UserId = loggedInUser.Id,
                            FullName = loggedInUser.FullName,
                            Email = loggedInUser.Email ?? string.Empty,
                            Role = roles.FirstOrDefault() ?? "No Role",
                            LoginAt = DateTime.Now
                        });
                        await _context.SaveChangesAsync();

                        //  Redirect based on role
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