using Microsoft.EntityFrameworkCore;
using BankFlow.Data;
using BankFlow.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace BankFlow.Services
{
    public class MenuService : IMenuService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MenuService> _logger;

        public MenuService(ApplicationDbContext context, ILogger<MenuService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<Menu>> GetMenusByProfileCodeAsync(int profileCode)
        {
            try
            {
                // Get parent menu IDs that the profile has access to
                var parentMenuIds = await _context.ProfileMenu
                    .Where(pm => pm.ProfileCode == profileCode)
                    .Select(pm => pm.MenuId)
                    .Distinct()
                    .ToListAsync();

                // Get all parent menus with their children
                var parentMenus = await _context.Menu
                    .Where(m => m.ParentId == null && parentMenuIds.Contains(m.Id))
                    .Include(m => m.Children)
                    .OrderBy(m => m.Order)
                    .ToListAsync();

                // Also get child menus that the profile has direct access to
                var childMenuIds = await _context.ProfileMenu
                    .Where(pm => pm.ProfileCode == profileCode)
                    .Select(pm => pm.MenuId)
                    .Distinct()
                    .ToListAsync();

                var childMenus = await _context.Menu
                    .Where(m => m.ParentId != null && childMenuIds.Contains(m.Id))
                    .ToListAsync();

                // Organize child menus under their parents and remove duplicates
                foreach (var parentMenu in parentMenus)
                {
                    if (parentMenu.Children != null)
                    {
                        // Filter children to only those the profile has access to and remove duplicates
                        var accessibleChildren = childMenus
                            .Where(cm => cm.ParentId == parentMenu.Id)
                            .GroupBy(cm => cm.MenuName) // Remove duplicates by name
                            .Select(g => g.First())
                            .OrderBy(cm => cm.Order)
                            .ToList();

                        parentMenu.Children = accessibleChildren;
                    }
                }

                return parentMenus;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving menus for profile code: {ProfileCode}", profileCode);
                return new List<Menu>();
            }
        }

        public async Task<List<Menu>> GetAllMenusAsync()
        {
            try
            {
                return await _context.Menu
                    .Include(m => m.Children)
                    .OrderBy(m => m.Order)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all menus");
                return new List<Menu>();
            }
        }

        public async Task<List<Menu>> GetParentMenusAsync()
        {
            try
            {
                return await _context.Menu
                    .Where(m => m.ParentId == null)
                    .OrderBy(m => m.Order)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving parent menus");
                return new List<Menu>();
            }
        }

        public async Task<List<Menu>> GetChildMenusAsync(int parentId)
        {
            try
            {
                return await _context.Menu
                    .Where(m => m.ParentId == parentId)
                    .OrderBy(m => m.Order)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving child menus for parent ID: {ParentId}", parentId);
                return new List<Menu>();
            }
        }

        public async Task<bool> AssignMenuToProfileAsync(int profileCode, int menuId)
        {
            try
            {
                // Check if the assignment already exists
                var existing = await _context.ProfileMenu
                    .FirstOrDefaultAsync(pm => pm.ProfileCode == profileCode && pm.MenuId == menuId);

                if (existing != null)
                    return true; // Already exists

                var profileMenu = new ProfileMenu
                {
                    ProfileCode = profileCode,
                    MenuId = menuId
                };

                _context.ProfileMenu.Add(profileMenu);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error assigning menu {MenuId} to profile {ProfileCode}", menuId, profileCode);
                return false;
            }
        }

        public async Task<bool> RemoveMenuFromProfileAsync(int profileCode, int menuId)
        {
            try
            {
                var profileMenu = await _context.ProfileMenu
                    .FirstOrDefaultAsync(pm => pm.ProfileCode == profileCode && pm.MenuId == menuId);

                if (profileMenu != null)
                {
                    _context.ProfileMenu.Remove(profileMenu);
                    await _context.SaveChangesAsync();
                }
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing menu {MenuId} from profile {ProfileCode}", menuId, profileCode);
                return false;
            }
        }

        public async Task<List<ProfileMenu>> GetProfileMenusAsync(int profileCode)
        {
            try
            {
                return await _context.ProfileMenu
                    .Where(pm => pm.ProfileCode == profileCode)
                    .Include(pm => pm.Menu)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving profile menus for profile code: {ProfileCode}", profileCode);
                return new List<ProfileMenu>();
            }
        }

        public async Task<List<Profile>> GetAllProfilesAsync()
        {
            try
            {
                return await _context.Profiles
                    .Where(p => p.ProfileStat == 1)
                    .OrderBy(p => p.ProfileCode)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all profiles");
                return new List<Profile>();
            }
        }

        // New method to get menu hierarchy properly
        public async Task<List<Menu>> GetMenuHierarchyByProfileAsync(int profileCode)
        {
            try
            {
                // Get all menu IDs that the profile has access to
                var accessibleMenuIds = await _context.ProfileMenu
                    .Where(pm => pm.ProfileCode == profileCode)
                    .Select(pm => pm.MenuId)
                    .Distinct()
                    .ToListAsync();

                // Get all menus (both parents and children) that are accessible
                var allAccessibleMenus = await _context.Menu
                    .Where(m => accessibleMenuIds.Contains(m.Id))
                    .ToListAsync();

                // Build hierarchy: parent menus with their accessible children
                var parentMenus = allAccessibleMenus
                    .Where(m => m.ParentId == null)
                    .OrderBy(m => m.Order)
                    .ToList();

                foreach (var parentMenu in parentMenus)
                {
                    parentMenu.Children = allAccessibleMenus
                        .Where(m => m.ParentId == parentMenu.Id)
                        .GroupBy(m => m.MenuName) // Remove duplicates by name
                        .Select(g => g.First())
                        .OrderBy(m => m.Order)
                        .ToList();
                }

                return parentMenus;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving menu hierarchy for profile code: {ProfileCode}", profileCode);
                return new List<Menu>();
            }
        }
    }
}