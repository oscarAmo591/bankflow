using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Threading.Tasks;
using BankFlow.Services;
using BankFlow.Models;
using System.Linq;
using System.Security.Claims;

using System.Collections.Generic;

namespace BankFlow.Controllers
{
    [Authorize]
    [Route("admin/menus")]
    public class MenuManagementController : Controller
    {
        private readonly IMenuService _menuService;
        private readonly AuditLogService _auditService;
        private const int AdminProfileCode = 1;

        public MenuManagementController(IMenuService menuService, AuditLogService auditService)
        {
            _menuService = menuService;
            _auditService = auditService;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        private int CurrentProfileCode => int.Parse(User.FindFirstValue("ProfileCode"));

        // -------------------- LIST PROFILES --------------------
        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var profiles = await _menuService.GetAllProfilesAsync();
            await _auditService.LogAsync(CurrentUserId, "Menu Management",
                "Visited the menus page to view available profiles");
            return View(profiles);
        }

        // -------------------- MANAGE PROFILE MENUS --------------------
        [HttpGet("manage")]
        public async Task<IActionResult> ManageProfileMenus(int profileCode)
        {
            var allMenus = await _menuService.GetAllMenusAsync();
            var profileMenus = await _menuService.GetProfileMenusAsync(profileCode);
            var pendingActions = await _menuService.GetFilteredPendingActionsAsync(null, 0);
            var profilePending = pendingActions.Where(p => p.ProfileCode == profileCode).ToList();
            var profile = await _menuService.GetProfileByCodeAsync(profileCode);

            ViewBag.Profile = profile;
            ViewBag.AllMenus = allMenus;
            ViewBag.ProfileMenus = profileMenus.Where(pm => pm.GrantAccess).Select(pm => pm.MenuId).ToList();
            ViewBag.PendingActions = profilePending;

            await _auditService.LogAsync(CurrentUserId, "Menu Management",
                $"Visited manage profile menus page for profile '{profile?.ProfileName}'");

            return View();
        }

        // -------------------- REQUEST MENU ACTION --------------------
        [HttpPost("request")]
        public async Task<IActionResult> RequestMenuAction(int profileCode, List<int> menuIds)
        {
            if (CurrentProfileCode != AdminProfileCode)
            {
                TempData["Error"] = "Only admins can request menu changes.";
                return RedirectToAction("ManageProfileMenus", new { profileCode });
            }

            var profile = await _menuService.GetProfileByCodeAsync(profileCode);
            var currentMenus = await _menuService.GetProfileMenusAsync(profileCode);
            var currentMenuIds = currentMenus.Where(pm => pm.GrantAccess).Select(pm => pm.MenuId).ToList();
            var allMenus = await _menuService.GetAllMenusAsync();

            // Ensure parent is checked if any child is selected
            if (menuIds != null)
            {
                foreach (var parent in allMenus.Where(m => m.Children != null && m.Children.Any()))
                {
                    var childIds = parent.Children.Select(c => c.Id);
                    if (childIds.Any(cid => menuIds.Contains(cid)) && !menuIds.Contains(parent.Id))
                        menuIds.Add(parent.Id);
                }
            }

            var toAssign = menuIds?.Except(currentMenuIds).ToList() ?? new List<int>();
            var toRemove = currentMenuIds.Except(menuIds ?? new List<int>()).ToList();

            foreach (var id in toAssign)
            {
                var menu = allMenus.FirstOrDefault(m => m.Id == id);
                await _menuService.RequestMenuActionAsync(profileCode, id, "assign", CurrentUserId, CurrentProfileCode);
                await _auditService.LogAsync(CurrentUserId, "Menu Management",
                    $"Requested action to assign rights for menu '{menu?.MenuName}' to profile '{profile?.ProfileName}'");
            }

            foreach (var id in toRemove)
            {
                var menu = allMenus.FirstOrDefault(m => m.Id == id);
                await _menuService.RequestMenuActionAsync(profileCode, id, "remove", CurrentUserId, CurrentProfileCode);
                await _auditService.LogAsync(CurrentUserId, "Menu Management",
                    $"Requested action to remove rights for menu '{menu?.MenuName}' from profile '{profile?.ProfileName}'");
            }

            if (!toAssign.Any() && !toRemove.Any())
                TempData["Error"] = "No changes detected.";
            else
                TempData["Success"] = "Menu access change requests submitted for approval.";

            return RedirectToAction("ManageProfileMenus", new { profileCode });
        }

        // -------------------- APPROVE ACTION --------------------
        [HttpPost("approve")]
        public async Task<IActionResult> Approve(int id)
        {
            if (CurrentProfileCode != AdminProfileCode)
                return Unauthorized("Only admins can approve actions.");

            var result = await _menuService.ApproveMenuActionAsync(id, CurrentUserId, CurrentProfileCode);

            TempData[result ? "Success" : "Error"] =
                result ? "Action approved successfully" : "Failed to approve action";

            return RedirectToAction("PendingActions");
        }

        // -------------------- REJECT ACTION --------------------
        [HttpPost("reject")]
        public async Task<IActionResult> Reject(int id, string reason)
        {
            if (CurrentProfileCode != AdminProfileCode)
                return Unauthorized("Only admins can reject actions.");

            var result = await _menuService.RejectMenuActionAsync(id, CurrentUserId, reason, CurrentProfileCode);

            TempData[result ? "Success" : "Error"] =
                result ? "Action rejected" : "Failed to reject action";

            return RedirectToAction("PendingActions");
        }

        // -------------------- PENDING ACTIONS PAGE --------------------
        [HttpGet("pending")]
        public async Task<IActionResult> PendingActions()
        {
            if (CurrentProfileCode != AdminProfileCode)
                return Unauthorized();

            ViewBag.Profiles = await _menuService.GetAllProfilesAsync();
            ViewBag.Menus = await _menuService.GetAllMenusAsync();

            await _auditService.LogAsync(CurrentUserId, "Menu Management",
                "Visited the pending menu actions page to view available pending actions");

            return View(); // The view will call LoadPendingMenuActions via JS
        }

        // -------------------- LOAD PENDING ACTIONS FOR FILTER --------------------
        [HttpPost("LoadPendingMenuActions")]
        public async Task<IActionResult> LoadPendingMenuActions([FromBody] PendingMenuFilter filter)
        {
            var pending = await _menuService.GetFilteredPendingActionsAsync(filter, CurrentUserId);

            var result = pending.Select(p => new
            {
                id = p.Id,
                profileName = p.Profile.ProfileName,
                menuName = p.Menu.MenuName,
                actionType = p.ActionType,
                requestedBy = p.CreatedBy != null ?
                              $"{p.CreatedByUser.FullNames} {p.CreatedByUser.FullNames}" :
                              "Unknown",
                requestedAt = p.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                status = p.Status,
                canApprove = CurrentProfileCode == 1
            }).ToList();

            return Json(result);
        }


    }
}
