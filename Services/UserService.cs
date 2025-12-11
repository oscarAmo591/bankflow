using BankFlow.Data;
using BankFlow.Models;  
using BankFlow.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BankFlow.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<UserService> _logger;

        public UserService(ApplicationDbContext context, ILogger<UserService> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Calculates the next available integer UserCode by finding the maximum existing code and incrementing it.
        /// </summary>
        /// <returns>The next sequential UserCode (e.g., 104 if max is 103, or 101 if table is empty).</returns>
        public async Task<int> CalculateNextUserCodeAsync()
        {
            try
            {
                // Use MaxAsync on a nullable integer to safely handle an empty table (Max will be null).
                var maxCode = await _context.Users
                    .Select(u => (int?)u.UserCode)
                    .MaxAsync();

                // If maxCode is null (empty table), default to 100, then increment to 101.
                // Otherwise, increment the existing max code.
                int nextCode = (maxCode ?? 100) + 1;

                _logger.LogInformation("Next UserCode calculated: {NextCode}", nextCode);
                return nextCode;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating next UserCode.");
                // Return a starting point or a specific error code in a failure scenario
                return 101;
            }
        }

        public async Task<User> AuthenticateAsync(string username, string password)
        {
            try
            {
                _logger.LogInformation("Authentication attempt for user: {Username}", username);

                if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                {
                    _logger.LogWarning("Authentication failed: Username or password is empty");
                    return null;
                }

                // Get user - NO TRANSACTION for read operation
                var user = await _context.Users
                    .AsNoTracking()
                    .Include(u => u.Profile)
                    .Include(u => u.Department)
                    .FirstOrDefaultAsync(u =>
                        u.UserName.ToLower() == username.ToLower() &&
                        u.UserStat == 1);

                if (user == null)
                {
                    _logger.LogWarning("Authentication failed: User not found or inactive - {Username}", username);
                    return null;
                }

                // Check if user is locked
                if (user.Attempts >= 5)
                {
                    _logger.LogWarning("Authentication failed: User account locked - {Username}", username);
                    return null;
                }

                // Verify password
                var hashedPassword = HashPassword(password, user.Salt);
                if (user.Pwd != hashedPassword)
                {
                    _logger.LogWarning("Authentication failed: Invalid password for user - {Username}", username);

                    // Simple update without transaction
                    var userToUpdate = await _context.Users.FindAsync(user.Id);
                    if (userToUpdate != null)
                    {
                        userToUpdate.Attempts++;
                        userToUpdate.LastLogin = DateTime.UtcNow;
                        await _context.SaveChangesAsync();
                    }

                    return null;
                }

                // Successful authentication
                _logger.LogInformation("Authentication successful for user: {Username}", username);

                // Reset attempts - Simple update without transaction
                var authenticatedUser = await _context.Users.FindAsync(user.Id);
                if (authenticatedUser != null)
                {
                    authenticatedUser.Attempts = 0;
                    authenticatedUser.LastLogin = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }

                return user;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during authentication for user: {Username}", username);
                return null;
            }
        }

        public async Task<bool> UpdateUserAsync(UserEditViewModel model, int createdBy)
        {
            // 1. Fetch the existing user to get immutable data (e.g., UserCode)
            var existingUser = await _context.Users.FindAsync(model.Id);
            if (existingUser == null) return false;

            // 2. Create the payload string for the Pending Action
            var payload = JsonSerializer.Serialize(model);

            // 3. Create the PendingUserAction record
            var pendingAction = new PendingUserAction
            {
                Id = model.Id,
                ActionType = "UPDATE",
                Status = "PENDING",
                UserData = payload,
                CreatedBy = createdBy,
                CreatedDate = DateTime.Now
            };

            _context.PendingUserActions.Add(pendingAction);
            await _context.SaveChangesAsync();

            // NOTE: The actual User record is only updated in ApproveUserActionAsync!

            return true;
        }
        public async Task<List<User>> GetUsersAsync()
        {
            try
            {
                return await _context.Users
                    .AsNoTracking()
                    .Include(u => u.Profile)
                    .Include(u => u.Department)
                    .Where(u => u.UserStat != 5) // Exclude deleted users
                    .OrderBy(u => u.UserName)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving users list");
                return new List<User>();
            }
        }

        public async Task<User> GetUserByIdAsync(int id)
        {
            try
            {
                return await _context.Users
                    .AsNoTracking()
                    .Include(u => u.Profile)
                    .Include(u => u.Department)
                    .FirstOrDefaultAsync(u => u.Id == id && u.UserStat != 5);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving user by ID: {UserId}", id);
                return null;
            }
        }

        public async Task<User> GetUserByUsernameAsync(string username)
        {
            try
            {
                return await _context.Users
                    .AsNoTracking()
                    .Include(u => u.Profile)
                    .Include(u => u.Department)
                    .FirstOrDefaultAsync(u =>
                        u.UserName.ToLower() == username.ToLower() &&
                        u.UserStat != 5);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving user by username: {Username}", username);
                return null;
            }
        }

        public async Task<bool> CreateUserAsync(User user, int createdBy)
        {
            try
            {
                // Validate user data
                if (user == null || string.IsNullOrWhiteSpace(user.UserName))
                {
                    _logger.LogWarning("User creation failed: Invalid user data");
                    return false;
                }

                // Check if username already exists
                var existingUser = await _context.Users
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.UserName.ToLower() == user.UserName.ToLower());

                if (existingUser != null)
                {
                    _logger.LogWarning("User creation failed: Username already exists - {Username}", user.UserName);
                    return false;
                }

                // --- NEW LOGIC: Calculate and assign the UserCode ---
                user.UserCode = await CalculateNextUserCodeAsync();
                // --- END NEW LOGIC ---

                // Generate salt and hash password
                user.Salt = GenerateSalt();
                // Note: The caller should ensure user.Pwd contains the clear text password
                user.Pwd = HashPassword(user.Pwd, user.Salt);
                user.CreateDate = DateTime.UtcNow;
                user.LastPwdChangeDate = DateTime.UtcNow;
                user.Attempts = 0;
                user.CreatedBy = createdBy;

                // Create pending action for maker-checker
                var pendingAction = new PendingUserAction
                {
                    ActionType = "CREATE",
                    // The serialized user object now contains the generated UserCode
                    UserData = System.Text.Json.JsonSerializer.Serialize(user),
                    CreatedBy = createdBy,
                    CreatedDate = DateTime.UtcNow,
                    Status = "PENDING"
                };

                _context.PendingUserActions.Add(pendingAction);
                await _context.SaveChangesAsync();

                _logger.LogInformation("User creation request submitted: {Username} with UserCode: {UserCode}", user.UserName, user.UserCode);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user: {Username}", user?.UserName);
                return false;
            }
        }

        public async Task<bool> UpdateUserAsync(User user, int updatedBy)
        {
            try
            {
                var existingUser = await _context.Users.FindAsync(user.Id);
                if (existingUser == null)
                {
                    _logger.LogWarning("User update failed: User not found - ID: {UserId}", user.Id);
                    return false;
                }

                // Create pending action for maker-checker
                var pendingAction = new PendingUserAction
                {
                    ActionType = "EDIT",
                    UserData = System.Text.Json.JsonSerializer.Serialize(user),
                    CurrentData = System.Text.Json.JsonSerializer.Serialize(existingUser),
                    CreatedBy = updatedBy,
                    CreatedDate = DateTime.UtcNow,
                    Status = "PENDING"
                };

                _context.PendingUserActions.Add(pendingAction);
                await _context.SaveChangesAsync();

                _logger.LogInformation("User update request submitted: {Username}", user.UserName);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user: {UserId}", user.Id);
                return false;
            }
        }

        public async Task<bool> DeleteUserAsync(int userId, int deletedBy)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    _logger.LogWarning("User deletion failed: User not found - ID: {UserId}", userId);
                    return false;
                }

                // Create pending action for maker-checker
                var pendingAction = new PendingUserAction
                {
                    ActionType = "DELETE",
                    UserData = System.Text.Json.JsonSerializer.Serialize(user),
                    CreatedBy = deletedBy,
                    CreatedDate = DateTime.UtcNow,
                    Status = "PENDING"
                };

                _context.PendingUserActions.Add(pendingAction);
                await _context.SaveChangesAsync();

                _logger.LogInformation("User deletion request submitted: {Username}", user.UserName);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user: {UserId}", userId);
                return false;
            }
        }

        public async Task<bool> ChangePasswordAsync(int userId, string newPassword)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    _logger.LogWarning("Password change failed: User not found - ID: {UserId}", userId);
                    return false;
                }

                user.Salt = GenerateSalt();
                user.Pwd = HashPassword(newPassword, user.Salt);
                user.LastPwdChangeDate = DateTime.UtcNow;
                user.ChangePwd = false; // Reset password change flag
                user.Attempts = 0;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Password changed successfully for user: {UserId}", userId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password for user: {UserId}", userId);
                return false;
            }
        }

        public async Task<List<PendingUserAction>> GetPendingUserActionsAsync()
        {
            try
            {
                return await _context.PendingUserActions
                    .Where(p => p.Status == "PENDING")
                    .OrderByDescending(p => p.CreatedDate)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving pending user actions");
                return new List<PendingUserAction>();
            }
        }

        public async Task<bool> ApproveUserActionAsync(int actionId, int approvedBy)
        {
            try
            {
                var action = await _context.PendingUserActions.FindAsync(actionId);
                if (action == null || action.Status != "PENDING")
                {
                    _logger.LogWarning("Action approval failed: Action not found or not pending - ID: {ActionId}", actionId);
                    return false;
                }

                var user = System.Text.Json.JsonSerializer.Deserialize<User>(action.UserData);

                if (user.CreateDate == DateTime.MinValue)
                {
                    // Set it to a safe value, typically the current date, or a known minimum date > 1753
                    user.CreateDate = DateTime.UtcNow;
                }

                if (user.LastPwdChangeDate == DateTime.MinValue)
                {
                    // Set it to a safe value, typically the current date, or a known minimum date > 1753
                    user.LastPwdChangeDate = DateTime.UtcNow;
                }
                switch (action.ActionType)
                {
                    case "CREATE":
                        // User object already has the correct UserCode assigned from CreateUserAsync
                        _context.Users.Add(user);
                        break;
                    case "EDIT":
                        var existingUser = await _context.Users.FindAsync(user.Id);
                        if (existingUser != null)
                        {
                            if(user.Pwd==null)
                            { user.Pwd = existingUser.Pwd; }

                            if (user.Salt == null)
                            { user.Salt = existingUser.Salt; }
                            // This line is key to applying all properties from the deserialized object
                            _context.Entry(existingUser).CurrentValues.SetValues(user);
                        }
                        break;
                    case "DELETE":
                        var userToDelete = await _context.Users.FindAsync(user.Id);
                        if (userToDelete != null)
                        {
                            userToDelete.UserStat = 5; // Mark as deleted
                        }
                        break;
                }

                action.Status = "APPROVED";
                action.ApprovedBy = approvedBy;
                action.ApprovedDate = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation("User action approved: {ActionType} for user ID: {UserId}", action.ActionType, user.Id);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving user action: {ActionId}", actionId);
                return false;
            }
        }

        public async Task<bool> RejectUserActionAsync(int actionId, int rejectedBy, string reason)
        {
            try
            {
                var action = await _context.PendingUserActions.FindAsync(actionId);
                if (action == null || action.Status != "PENDING")
                {
                    _logger.LogWarning("Action rejection failed: Action not found or not pending - ID: {ActionId}", actionId);
                    return false;
                }

                action.Status = "REJECTED";
                action.ApprovedBy = rejectedBy; // Re-using ApprovedBy for who actioned it (RejectedBy)
                action.ApprovedDate = DateTime.UtcNow; // Re-using ApprovedDate for when actioned (RejectedDate)
                action.RejectionReason = reason;

                await _context.SaveChangesAsync();

                _logger.LogInformation("User action rejected: {ActionType} - Reason: {Reason}", action.ActionType, reason);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting user action: {ActionId}", actionId);
                return false;
            }
        }

        public async Task<bool> ResetLoginAttemptsAsync(int userId)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null) return false;

                user.Attempts = 0;
                await _context.SaveChangesAsync();

                _logger.LogInformation("Login attempts reset for user: {UserId}", userId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting login attempts for user: {UserId}", userId);
                return false;
            }
        }

        public async Task<bool> LockUserAsync(int userId)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null) return false;

                user.UserStat = 6; // Locked status
                await _context.SaveChangesAsync();

                _logger.LogInformation("User locked: {UserId}", userId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error locking user: {UserId}", userId);
                return false;
            }
        }

        public async Task<bool> UnlockUserAsync(int userId)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user == null) return false;

                user.UserStat = 1; // Active status
                user.Attempts = 0;
                await _context.SaveChangesAsync();

                _logger.LogInformation("User unlocked: {UserId}", userId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unlocking user: {UserId}", userId);
                return false;
            }
        }

        #region Helper Methods

        private string GenerateSalt()
        {
            var bytes = new byte[16];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return Convert.ToHexString(bytes).ToLower();
        }

        private string HashPassword(string password, string salt)
        {
            using var sha256 = SHA256.Create();
            var saltedPassword = password + salt;
            var bytes = Encoding.UTF8.GetBytes(saltedPassword);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToHexString(hash).ToLower();
        }

        public async Task<bool> UpdateSessionIdAsync(int userId, string newSessionId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == userId);
            if (user == null) return false;

            user.CurrentSessionId = newSessionId;
            await _context.SaveChangesAsync();

            return true;
        }

        #endregion
    }
}