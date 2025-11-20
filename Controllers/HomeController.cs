using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using BankFlow.Data;
using BankFlow.Models;
using BankFlow.Services;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace BankFlow.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IUserService _userService;
        private readonly IMenuService _menuService;

        public HomeController(ApplicationDbContext context, IUserService userService, IMenuService menuService)
        {
            _context = context;
            _userService = userService;
            _menuService = menuService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            // Only redirect to Dashboard if user is properly authenticated and exists in database
            if (User.Identity.IsAuthenticated && !string.IsNullOrEmpty(User.Identity.Name))
            {
                // Check if user actually exists and is active in the database
                var userExists = _context.Users.Any(u =>
                    u.UserName == User.Identity.Name &&
                    u.UserStat == 1);

                if (userExists)
                {
                    return RedirectToAction("Dashboard");
                }
                else
                {
                    // If user doesn't exist in database, sign them out
                    return RedirectToAction("Logout", "Account");
                }
            }

            // Show landing page for non-authenticated users
            return View();
        }

        [Authorize]
        public async Task<IActionResult> Dashboard()
        {
            var username = User.Identity.Name;

            // Get user with profile and department information
            var user = await _context.Users
                .Include(u => u.Profile)
                .Include(u => u.Department)
                .FirstOrDefaultAsync(u => u.UserName == username && u.UserStat == 1);

            if (user == null)
            {
                // If user not found or inactive, log them out
                return RedirectToAction("Logout", "Account");
            }

            // Get dashboard statistics
            var users = await _userService.GetUsersAsync();
            var profiles = await _context.Profiles
                .Where(p => p.ProfileStat == 1)
                .ToListAsync();
            var pendingActions = await _userService.GetPendingUserActionsAsync();

            var recentActivities = await _context.Users
                .Where(u => u.LastLogin.HasValue && u.UserStat == 1)
                .OrderByDescending(u => u.LastLogin)
                .Take(10)
                .Select(u => new UserActivity
                {
                    UserName = u.UserName,
                    FullName = u.FullNames,
                    ActivityType = "Login",
                    Timestamp = u.LastLogin.Value,
                    Description = $"{u.FullNames} logged into the system"
                })
                .ToListAsync();

            var viewModel = new DashboardViewModel
            {
                TotalUsers = users.Count,
                ActiveUsers = users.Count(u => u.UserStat == 1),
                LockedUsers = users.Count(u => u.UserStat == 6),
                TotalProfiles = profiles.Count,
                PendingActions = pendingActions.Count,
                Users = users.Take(50).ToList(),
                Profiles = profiles,
                RecentActivities = recentActivities,
                CurrentUser = new UserSummary
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    FullName = user.FullNames,
                    Email = user.Email,
                    ProfileName = user.Profile?.ProfileName ?? GetDefaultProfileName(user.ProfileCode),
                    DepartmentName = user.Department?.DepartmentName,
                    LastLogin = user.LastLogin,
                    UserStat = user.UserStat
                }
            };

            ViewBag.UserName = user.UserName;
            ViewBag.FullName = user.FullNames;
            ViewBag.ProfileCode = user.ProfileCode.ToString();
            ViewBag.ProfileName = user.Profile?.ProfileName ?? GetDefaultProfileName(user.ProfileCode);
            ViewBag.Email = user.Email;

            return View(viewModel);
        }

        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var username = User.Identity.Name;

            var user = await _context.Users
                .Include(u => u.Profile)
                .Include(u => u.Department)
                .FirstOrDefaultAsync(u => u.UserName == username && u.UserStat == 1);

            if (user == null)
            {
                return RedirectToAction("Logout", "Account");
            }

            var profileName = user.Profile?.ProfileName ?? GetDefaultProfileName(user.ProfileCode);

            ViewBag.UserName = user.UserName;
            ViewBag.FullName = user.FullNames;
            ViewBag.ProfileCode = user.ProfileCode.ToString();
            ViewBag.ProfileName = profileName;
            ViewBag.Email = user.Email;
            ViewBag.Role = profileName;
            ViewBag.CreatedAt = user.CreateDate;
            ViewBag.Department = user.Department?.DepartmentName ?? "Not assigned";
            ViewBag.PhoneNo = user.PhoneNo;
            ViewBag.LastLogin = user.LastLogin?.ToString("MMMM dd, yyyy 'at' hh:mm tt") ?? "Never";
            ViewBag.Status = user.UserStat == 1 ? "Active" : user.UserStat == 6 ? "Locked" : "Inactive";

            return View();
        }

        // ... rest of your existing methods

        private string GetDefaultProfileName(int profileCode)
        {
            return profileCode switch
            {
                1 => "Administrator",
                2 => "Manager",
                3 => "User",
                4 => "Viewer",
                _ => "User"
            };
        }
    }
}