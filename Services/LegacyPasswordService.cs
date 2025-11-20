using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using BankFlow.Data;
using BankFlow.Models;

namespace BankFlow.Services
{
    public class LegacyPasswordService
    {
        private readonly ApplicationDbContext _context;

        public LegacyPasswordService(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Verify a user's password using the legacy SHA256 + salt system
        /// </summary>
        public bool VerifyPassword(string username, string password)
        {
            try
            {
                var user = _context.Users.FirstOrDefault(u => u.UserName == username && u.UserStat == 1);
                if (user == null) return false;

                var computedHash = HashPasswordWithSalt(password, user.Salt);
                return string.Equals(computedHash, user.Pwd, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error verifying password: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Update a user's password using legacy system
        /// </summary>
        public async Task<bool> UpdateUserPassword(string username, string newPassword)
        {
            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserName == username);

                if (user == null)
                {
                    Console.WriteLine($"User '{username}' not found.");
                    return false;
                }

                var newSalt = GenerateSalt();
                var newHashedPassword = HashPasswordWithSalt(newPassword, newSalt);

                user.Pwd = newHashedPassword;
                user.Salt = newSalt;
                user.LastPwdChangeDate = DateTime.UtcNow;
                user.ChangePwd = false;

                await _context.SaveChangesAsync();

                Console.WriteLine($"Password updated for user '{username}'");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating password: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Reset all users to a default password
        /// </summary>
        public async Task ResetAllPasswords(string defaultPassword = "Password123!")
        {
            var users = await _context.Users.ToListAsync();

            foreach (var user in users)
            {
                var newSalt = GenerateSalt();
                var newHashedPassword = HashPasswordWithSalt(defaultPassword, newSalt);

                user.Pwd = newHashedPassword;
                user.Salt = newSalt;
                user.LastPwdChangeDate = DateTime.UtcNow;
                user.ChangePwd = true;

                Console.WriteLine($"Reset password for: {user.UserName}");
            }

            await _context.SaveChangesAsync();
            Console.WriteLine("All passwords have been reset.");
        }

        #region Private Methods

        private string HashPasswordWithSalt(string password, string salt)
        {
            using var sha256 = SHA256.Create();
            var saltedPassword = password + salt;
            var bytes = Encoding.UTF8.GetBytes(saltedPassword);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToHexString(hash).ToLower();
        }

        private string GenerateSalt()
        {
            var bytes = new byte[16];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return Convert.ToHexString(bytes).ToLower();
        }

        #endregion
    }
}