using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using BankFlow.Data;
using BankFlow.Models;
using Microsoft.AspNetCore.Identity;

namespace BankFlow.Services
{
    public class PasswordUpdateService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;

        public PasswordUpdateService(ApplicationDbContext context, IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        // Method to update a specific user's password using Identity hasher
        public async Task<bool> UpdateUserPassword(string username, string plainTextPassword)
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

                // Hash the password using ASP.NET Core Identity's PasswordHasher
                var newHashedPassword = _passwordHasher.HashPassword(user, plainTextPassword);

                // Update user with new password hash
                //user.PasswordHash = newHashedPassword;
                user.LastPwdChangeDate = DateTime.UtcNow;
                user.ChangePwd = false; // Reset change password flag

                await _context.SaveChangesAsync();

                Console.WriteLine($"Password updated successfully for user '{username}'");
                Console.WriteLine($"New Password Hash: {newHashedPassword}");

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating password for user '{username}': {ex.Message}");
                return false;
            }
        }

        // Method to update all users with default passwords
        public async Task UpdateAllUsersWithDefaultPassword(string defaultPassword = "Admin123!")
        {
            var users = await _context.Users.ToListAsync();

            foreach (var user in users)
            {
                // Hash the password using ASP.NET Core Identity's PasswordHasher
                var newHashedPassword = _passwordHasher.HashPassword(user, defaultPassword);

                //user.PasswordHash = newHashedPassword;
                user.LastPwdChangeDate = DateTime.UtcNow;
                user.ChangePwd = true; // Force password change on next login

                Console.WriteLine($"Updated user: {user.UserName}");
                Console.WriteLine($"New Password Hash: {newHashedPassword}");
                Console.WriteLine("---");
            }

            await _context.SaveChangesAsync();
            Console.WriteLine("All user passwords have been updated.");
        }

        // Verify if a password matches the hash using Identity's verifier
        public bool VerifyPassword(string username, string plainTextPassword)
        {
            var user = _context.Users.FirstOrDefault(u => u.UserName == username);
            if (user == null) return false;

            var result = _passwordHasher.VerifyHashedPassword(user, user.Pwd, plainTextPassword);
            return result != PasswordVerificationResult.Failed;
        }

        // Method to migrate existing users from old Salt/Pwd system to PasswordHash
        public async Task<bool> MigrateUserFromLegacySystem(string username, string plainTextPassword)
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

                // Hash the password using the new system
                var newHashedPassword = _passwordHasher.HashPassword(user, plainTextPassword);

                // Update user with new password hash
                //user.PasswordHash = newHashedPassword;
                user.LastPwdChangeDate = DateTime.UtcNow;
                user.ChangePwd = false;

                await _context.SaveChangesAsync();

                Console.WriteLine($"User '{username}' migrated to new password system successfully.");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error migrating user '{username}': {ex.Message}");
                return false;
            }
        }

        // Check if a user needs password migration (has PasswordHash empty or null)
        public async Task<bool> UserNeedsPasswordMigration(string username)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.UserName == username);

            //return user != null && string.IsNullOrEmpty(user.PasswordHash);
            return user != null && string.IsNullOrEmpty(user.Pwd);
        }
    }
}