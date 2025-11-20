using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Threading.Tasks;
using BankFlow.Services;
using BankFlow.Models;
using System.Linq;

namespace BankFlow.Controllers
{
    [Authorize]
    public class MenuManagementController : Controller
    {
        private readonly IMenuService _menuService;

        public MenuManagementController(IMenuService menuService)
        {
            _menuService = menuService;
        }

        public async Task<IActionResult> Index()
        {
            var profiles = await _menuService.GetAllProfilesAsync();
            return View(profiles);
        }

        [HttpGet]
        public async Task<IActionResult> ManageProfileMenus(int profileCode)
        {
            var profile = (await _menuService.GetAllProfilesAsync())
                .FirstOrDefault(p => p.ProfileCode == profileCode);

            if (profile == null)
            {
                return NotFound();
            }

            var allMenus = await _menuService.GetAllMenusAsync();
            var profileMenus = await _menuService.GetProfileMenusAsync(profileCode);

            ViewBag.Profile = profile;
            ViewBag.AllMenus = allMenus;
            ViewBag.ProfileMenus = profileMenus.Select(pm => pm.MenuId).ToList();

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AssignMenu(int profileCode, int menuId)
        {
            var result = await _menuService.AssignMenuToProfileAsync(profileCode, menuId);
            if (result)
            {
                TempData["Success"] = "Menu assigned successfully";
            }
            else
            {
                TempData["Error"] = "Failed to assign menu";
            }
            return RedirectToAction("ManageProfileMenus", new { profileCode });
        }

        [HttpPost]
        public async Task<IActionResult> RemoveMenu(int profileCode, int menuId)
        {
            var result = await _menuService.RemoveMenuFromProfileAsync(profileCode, menuId);
            if (result)
            {
                TempData["Success"] = "Menu removed successfully";
            }
            else
            {
                TempData["Error"] = "Failed to remove menu";
            }
            return RedirectToAction("ManageProfileMenus", new { profileCode });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfileMenus(int profileCode, List<int> menuIds)
        {
            try
            {
                // Get current profile menus
                var currentProfileMenus = await _menuService.GetProfileMenusAsync(profileCode);
                var currentMenuIds = currentProfileMenus.Select(pm => pm.MenuId).ToList();

                // Menus to add
                var menusToAdd = menuIds.Except(currentMenuIds);
                foreach (var menuId in menusToAdd)
                {
                    await _menuService.AssignMenuToProfileAsync(profileCode, menuId);
                }

                // Menus to remove
                var menusToRemove = currentMenuIds.Except(menuIds);
                foreach (var menuId in menusToRemove)
                {
                    await _menuService.RemoveMenuFromProfileAsync(profileCode, menuId);
                }

                TempData["Success"] = "Profile menus updated successfully";
            }
            catch
            {
                TempData["Error"] = "Failed to update profile menus";
            }

            return RedirectToAction("ManageProfileMenus", new { profileCode });
        }
    }
}