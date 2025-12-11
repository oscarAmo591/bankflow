using System.Collections.Generic;
using System.Threading.Tasks;
using BankFlow.Models;

namespace BankFlow.Services
{
    public interface IUserService
    {
        Task<User> AuthenticateAsync(string username, string password);
        Task<List<User>> GetUsersAsync();
        Task<User> GetUserByIdAsync(int id);
        Task<User> GetUserByUsernameAsync(string username);
        Task<bool> CreateUserAsync(User user, int createdBy);
        Task<bool> UpdateUserAsync(User user, int updatedBy);
        Task<bool> DeleteUserAsync(int userId, int deletedBy);
        Task<bool> ChangePasswordAsync(int userId, string newPassword);
        Task<List<PendingUserAction>> GetPendingUserActionsAsync();
        Task<bool> ApproveUserActionAsync(int actionId, int approvedBy);
        Task<bool> RejectUserActionAsync(int actionId, int rejectedBy, string reason);
        Task<bool> ResetLoginAttemptsAsync(int userId);
        Task<bool> LockUserAsync(int userId);
        Task<bool> UnlockUserAsync(int userId);
        Task<int> CalculateNextUserCodeAsync();
        Task<bool> UpdateSessionIdAsync(int userId, string newSessionId);

    }
}