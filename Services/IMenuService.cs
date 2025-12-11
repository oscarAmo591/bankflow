using BankFlow.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BankFlow.Services
{
    public interface IMenuService
    {
        // Sidebar + Menu Access
        Task<List<Menu>> GetMenusByProfileCodeAsync(int profileCode);

        // Admin Pages
        Task<List<Menu>> GetAllMenusAsync();
        Task<List<Profile>> GetAllProfilesAsync();
        Task<List<ProfileMenu>> GetProfileMenusAsync(int profileCode);

        // Maker Request
        Task<bool> RequestMenuActionAsync(int profileCode, int menuId, string actionType, int createdByUserId, int makerProfileCode);

        // Checker Actions
        Task<bool> ApproveMenuActionAsync(int actionId, int checkerUserId, int checkerProfileCode);
        Task<bool> RejectMenuActionAsync(int actionId, int checkerUserId, string reason, int checkerProfileCode);

        // Pending Actions List
        Task<List<PendingMenuAction>> GetPendingActionsAsync();
        Task<Profile> GetProfileByCodeAsync(int profileCode);
        Task<List<PendingMenuAction>> GetFilteredPendingActionsAsync(PendingMenuFilter filter, int excludeUserId);


    }
}
