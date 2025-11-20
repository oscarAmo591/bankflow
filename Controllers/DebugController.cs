using BankFlow.Data;
using BankFlow.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace BankFlow.Controllers
{
    public class DebugController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DebugController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> CheckPasswords()
        {
            var users = await _context.Users.ToListAsync();
            var results = new List<string>();

            foreach (var user in users)
            {
                // Test common passwords
                var testPasswords = new[] { "password123", "admin", "Admin123", "password", "imbank" };
                var matches = new List<string>();

                foreach (var testPassword in testPasswords)
                {
                    var computedHash = HashPasswordWithSalt(testPassword, user.Salt);
                    if (computedHash == user.Pwd)
                    {
                        matches.Add(testPassword);
                    }
                }

                results.Add($"User: {user.UserName}, Salt: {user.Salt}, Hash: {user.Pwd}, Matches: {(matches.Any() ? string.Join(", ", matches) : "NONE")}");
            }

            return Content(string.Join("\n", results));
        }

        [HttpGet]
        public async Task<IActionResult> TestLogin(string username = "Admin1", string password = "password123")
        {
            try
            {
                // First, check if user exists without including Profile to avoid NULL issues
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserName == username);

                if (user == null)
                {
                    return Content($"FAIL: User '{username}' not found in database");
                }

                // Check UserStat
                if (user.UserStat != 1)
                {
                    return Content($"FAIL: User '{username}' is inactive (UserStat: {user.UserStat})");
                }

                // Test password
                var computedHash = HashPasswordWithSalt(password, user.Salt);
                var passwordMatches = computedHash == user.Pwd;

                // Now safely check profile
                string profileName = "None";
                if (user.ProfileCode > 0)
                {
                    var profile = await _context.Profiles.FirstOrDefaultAsync(p => p.Id == user.ProfileCode);
                    profileName = profile?.ProfileName ?? "Not Found";
                }

                return Content($"User: {username}\n" +
                             $"UserStat: {user.UserStat} (1 = active)\n" +
                             $"Password Entered: {password}\n" +
                             $"Stored Hash: {user.Pwd}\n" +
                             $"Computed Hash: {computedHash}\n" +
                             $"Hashes Match: {passwordMatches}\n" +
                             $"Profile: {profileName}\n" +
                             $"READY FOR LOGIN: {(passwordMatches ? "YES" : "NO")}");
            }
            catch (Exception ex)
            {
                return Content($"ERROR: {ex.Message}\n{ex.StackTrace}");
            }
        }

        [HttpGet]
        public async Task<IActionResult> CheckDatabaseNulls()
        {
            var users = await _context.Users.ToListAsync();
            var results = new List<string>();

            foreach (var user in users)
            {
                var nullFields = new List<string>();

                // Check each string field for NULL
                if (string.IsNullOrEmpty(user.UserName)) nullFields.Add("UserName");
                if (string.IsNullOrEmpty(user.FullNames)) nullFields.Add("FullNames");
                if (string.IsNullOrEmpty(user.PhoneNo)) nullFields.Add("PhoneNo");
                if (string.IsNullOrEmpty(user.Email)) nullFields.Add("Email");
                if (string.IsNullOrEmpty(user.Pwd)) nullFields.Add("Pwd");
                if (string.IsNullOrEmpty(user.Salt)) nullFields.Add("Salt");

                if (nullFields.Any())
                {
                    results.Add($"User: {user.UserName} has NULL fields: {string.Join(", ", nullFields)}");
                }
                else
                {
                    results.Add($"User: {user.UserName} - OK (no NULL fields)");
                }
            }

            return Content(string.Join("\n", results));
        }

        [HttpGet]
        public async Task<IActionResult> FixNullFields()
        {
            var users = await _context.Users.Where(u =>
                string.IsNullOrEmpty(u.UserName) ||
                string.IsNullOrEmpty(u.FullNames) ||
                string.IsNullOrEmpty(u.PhoneNo) ||
                string.IsNullOrEmpty(u.Email) ||
                string.IsNullOrEmpty(u.Pwd) ||
                string.IsNullOrEmpty(u.Salt)
            ).ToListAsync();

            if (!users.Any())
            {
                return Content("No NULL fields found - database is clean!");
            }

            foreach (var user in users)
            {
                if (string.IsNullOrEmpty(user.UserName)) user.UserName = "fixed_username";
                if (string.IsNullOrEmpty(user.FullNames)) user.FullNames = "Fixed User";
                if (string.IsNullOrEmpty(user.PhoneNo)) user.PhoneNo = "+000000000000";
                if (string.IsNullOrEmpty(user.Email)) user.Email = $"{user.UserName}@fixed.com";
                if (string.IsNullOrEmpty(user.Pwd)) user.Pwd = "fixed_hash_placeholder";
                if (string.IsNullOrEmpty(user.Salt)) user.Salt = "fixed_salt_placeholder";
            }

            await _context.SaveChangesAsync();
            return Content($"Fixed {users.Count} users with NULL fields");
        }

        [HttpGet]
        public async Task<IActionResult> SimpleLoginTest()
        {
            try
            {
                // Bypass all complex logic and try a direct login
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserName == "Admin1" && u.UserStat == 1);

                if (user == null)
                {
                    return Content("FAIL: Admin1 user not found or inactive");
                }

                var computedHash = HashPasswordWithSalt("password123", user.Salt);
                if (computedHash != user.Pwd)
                {
                    return Content($"FAIL: Password mismatch\nStored: {user.Pwd}\nComputed: {computedHash}");
                }

                // If we get here, password is correct
                return Content("SUCCESS: Admin1/password123 should work! The issue is elsewhere in the login process.");
            }
            catch (Exception ex)
            {
                return Content($"ERROR: {ex.Message}");
            }
        }

        private string HashPasswordWithSalt(string password, string salt)
        {
            using var sha256 = SHA256.Create();
            var saltedPassword = password + salt;
            var bytes = Encoding.UTF8.GetBytes(saltedPassword);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToHexString(hash).ToLower();
        }
    }
}