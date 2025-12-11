using BankFlow.Data;
using BankFlow.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Threading.Tasks;

namespace BankFlow.Controllers
{
    public class AccountController : Controller
    {
        private readonly IUserService _userService;
        private readonly AuditLogService _auditService;

        public AccountController(IUserService userService, AuditLogService auditService)
        {
            _userService = userService;
            _auditService = auditService;
        }

        // -----------------------------------------------------
        // LOGIN (GET)
        // -----------------------------------------------------
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity.IsAuthenticated)
                return RedirectToAction("Dashboard", "Home");

            return View();
        }

        // -----------------------------------------------------
        // LOGIN (POST)
        // -----------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password)
        {
            var user = await _userService.AuthenticateAsync(username, password);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password");
                return View();
            }

            // Generate a NEW session ID for this login (this invalidates all previous cookies)
            var newSessionId = Guid.NewGuid().ToString();

            // Persist to DB as the ONLY active session for this user
            await _userService.UpdateSessionIdAsync(user.Id, newSessionId);

            // Build claims, include the session ID
            var claims = new List<Claim>
    {
        new Claim(ClaimTypes.Name, user.UserName),
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim("SessionId", newSessionId),
        new Claim("ProfileCode", user.ProfileCode.ToString()),
        new Claim("FullNames", user.FullNames ?? user.UserName)
        // Add role claims if your app uses User.IsInRole(...)
        // new Claim(ClaimTypes.Role, user.RoleName)
    };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme,
                ClaimTypes.Name,
                ClaimTypes.Role // if you added role claims
            );

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            // (Optional) only if you use Server Session for other things; not needed for single-session enforcement
            HttpContext.Session.SetString("SessionId", newSessionId);

            await _auditService.LogAsync(user.Id, "Authentication", "Login");

            return RedirectToAction("Dashboard", "Home");
        }


        // -----------------------------------------------------
        // LOGOUT
        // -----------------------------------------------------
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            // Clear session in DB to invalidate all devices
            await _userService.UpdateSessionIdAsync(userId, null);

            await _auditService.LogAsync(userId, "Authentication", "Logout");

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();

            return RedirectToAction("Login");
        }

        // -----------------------------------------------------
        // ACCESS DENIED
        // -----------------------------------------------------
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
