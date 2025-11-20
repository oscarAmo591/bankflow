using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using BankFlow.Services;

namespace BankFlow.Controllers
{
    public class PasswordController : Controller
    {
        private readonly PasswordUpdateService _passwordService;

        public PasswordController(PasswordUpdateService passwordService)
        {
            _passwordService = passwordService;
        }

        [HttpPost]
        public async Task<IActionResult> UpdateUserPassword(string username, string newPassword)
        {
            var result = await _passwordService.UpdateUserPassword(username, newPassword);

            if (result)
            {
                return Json(new { success = true, message = $"Password updated for user '{username}'" });
            }
            else
            {
                return Json(new { success = false, message = $"Failed to update password for user '{username}'" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ResetAllPasswords(string defaultPassword = "Admin123!")
        {
            await _passwordService.UpdateAllUsersWithDefaultPassword(defaultPassword);
            return Json(new { success = true, message = "All passwords have been reset" });
        }

        // Simple page to update passwords
        public IActionResult Update()
        {
            return View();
        }
    }
}