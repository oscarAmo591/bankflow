using System.Collections.Generic;
using System.Threading.Tasks;
using BankFlow.Models;

namespace BankFlow.Services
{
    public interface IMenuService
    {
        Task<List<Menu>> GetMenusByProfileCodeAsync(int profileCode);
        Task<List<Menu>> GetMenuHierarchyByProfileAsync(int profileCode); // Add this line
        Task<List<Menu>> GetAllMenusAsync();
        Task<List<Menu>> GetParentMenusAsync();
        Task<List<Menu>> GetChildMenusAsync(int parentId);
        Task<bool> AssignMenuToProfileAsync(int profileCode, int menuId);
        Task<bool> RemoveMenuFromProfileAsync(int profileCode, int menuId);
        Task<List<ProfileMenu>> GetProfileMenusAsync(int profileCode);
        Task<List<Profile>> GetAllProfilesAsync();
    }
}