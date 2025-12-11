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
        private const int AdminProfileCode = 1; // Admin ProfileCode

        public MenuService(ApplicationDbContext context, ILogger<MenuService> logger)
        {
            _context = context;
            _logger = logger;
        }

        // -----------------------------------------------------------
        // GET MENUS FOR SIDEBAR
        // -----------------------------------------------------------
        public async Task<List<Menu>> GetMenusByProfileCodeAsync(int profileCode)
        {
            try
            {
                var accessibleMenuIds = await _context.ProfileMenu
                    .Where(pm => pm.ProfileCode == profileCode && pm.GrantAccess)
                    .Select(pm => pm.MenuId)
                    .ToListAsync();

                var allMenus = await _context.Menu
                    .Include(m => m.Children)
                    .ToListAsync();

                var parentMenus = allMenus
                    .Where(m => m.ParentId == null && accessibleMenuIds.Contains(m.Id))
                    .OrderBy(m => m.Order)
                    .ToList();

                foreach (var parent in parentMenus)
                {
                    parent.Children = allMenus
                        .Where(c => c.ParentId == parent.Id && accessibleMenuIds.Contains(c.Id))
                        .OrderBy(c => c.Order)
                        .ToList();
                }

                return parentMenus;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving menus");
                return new List<Menu>();
            }
        }

        // -----------------------------------------------------------
        // ADMIN — VIEW ALL MENUS
        // -----------------------------------------------------------
        public async Task<List<Menu>> GetAllMenusAsync()
        {
            return await _context.Menu.OrderBy(m => m.Order).ToListAsync();
        }

        public async Task<List<Profile>> GetAllProfilesAsync()
        {
            return await _context.Profiles.Where(p => p.ProfileStat == 1).ToListAsync();
        }

        public async Task<List<ProfileMenu>> GetProfileMenusAsync(int profileCode)
        {
            return await _context.ProfileMenu
                .Where(pm => pm.ProfileCode == profileCode)
                .ToListAsync();
        }

        public async Task<Profile> GetProfileByCodeAsync(int profileCode)
        {
            return await _context.Profiles
                .FirstOrDefaultAsync(p => p.ProfileCode == profileCode);
        }



        // --------------------------------------------------------------------
        // MAKER REQUEST — CREATE A PENDING ACTION
        // --------------------------------------------------------------------
        public async Task<bool> RequestMenuActionAsync(int profileCode, int menuId, string actionType, int createdByUserId, int makerProfileCode)
        {
            try
            {
                if (makerProfileCode != AdminProfileCode)
                    return false;

                var pending = new PendingMenuAction
                {
                    ProfileCode = profileCode,
                    MenuId = menuId,
                    ActionType = actionType,   // "assign" or "remove"
                    CreatedBy = createdByUserId,
                    CreatedAt = DateTime.Now,
                    Status = "pending"
                };

                _context.PendingMenuActions.Add(pending);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Maker failed to request menu action");
                return false;
            }
        }

        // --------------------------------------------------------------------
        // CHECKER — APPROVE ACTION
        // --------------------------------------------------------------------
        public async Task<bool> ApproveMenuActionAsync(int actionId, int checkerUserId, int checkerProfileCode)
        {
            if (checkerProfileCode != AdminProfileCode)
                return false;

            var action = await _context.PendingMenuActions
                .FirstOrDefaultAsync(x => x.Id == actionId);

            if (action == null) return false;

            // Enforce Maker ≠ Checker
            if (action.CreatedBy == checkerUserId)
                return false;

            try
            {
                action.Status = "approved";
                action.ApprovedBy = checkerUserId;
                action.ApprovedAt = DateTime.Now;

                if (action.ActionType == "assign")
                {
                    var existing = await _context.ProfileMenu
                        .FirstOrDefaultAsync(pm => pm.ProfileCode == action.ProfileCode &&
                                                   pm.MenuId == action.MenuId);

                    if (existing == null)
                    {
                        _context.ProfileMenu.Add(new ProfileMenu
                        {
                            ProfileCode = action.ProfileCode,
                            MenuId = action.MenuId,
                            GrantAccess = true
                        });
                    }
                    else
                    {
                        existing.GrantAccess = true;
                    }
                }
                else if (action.ActionType == "remove")
                {
                    var existing = await _context.ProfileMenu
                        .FirstOrDefaultAsync(pm => pm.ProfileCode == action.ProfileCode &&
                                                   pm.MenuId == action.MenuId);

                    if (existing != null)
                    {
                        _context.ProfileMenu.Remove(existing);
                    }
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Checker failed to approve menu action");
                return false;
            }
        }

        // --------------------------------------------------------------------
        // CHECKER — REJECT ACTION
        // --------------------------------------------------------------------
        public async Task<bool> RejectMenuActionAsync(int actionId, int checkerUserId, string reason, int checkerProfileCode)
        {
            if (checkerProfileCode != AdminProfileCode)
                return false;

            var action = await _context.PendingMenuActions
                .FirstOrDefaultAsync(x => x.Id == actionId);

            if (action == null) return false;

            // Enforce Maker ≠ Checker
            if (action.CreatedBy == checkerUserId)
                return false;

            try
            {
                action.Status = "rejected";
                action.ApprovedBy = checkerUserId;
                action.ApprovedAt = DateTime.Now;
                action.RejectionReason = reason;

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Checker failed to reject action");
                return false;
            }
        }

        // --------------------------------------------------------------------
        // GET ALL PENDING ACTIONS
        // --------------------------------------------------------------------
        public async Task<List<PendingMenuAction>> GetPendingActionsAsync()
        {
            return await _context.PendingMenuActions
                .Where(p => p.Status == "pending")
                .Include(p => p.Menu)
                .Include(p => p.Profile)
                .ToListAsync();
        }

        // -------------------- FILTERED PENDING ACTIONS --------------------

        public async Task<List<PendingMenuAction>> GetFilteredPendingActionsAsync(PendingMenuFilter filter, int excludeUserId)
        {
            var query = _context.PendingMenuActions
                .Include(p => p.Menu)
                .Include(p => p.Profile)
                .Include(p => p.CreatedByUser)   // navigation
                .Include(p => p.ApprovedByUser)  // navigation
                .AsQueryable();

            // Status
            query = query.Where(p => p.Status == "pending");

            // Exclude current user’s own requests
            if (excludeUserId > 0)
                query = query.Where(p => p.CreatedBy != excludeUserId);

            if (filter != null)
            {
                if (filter.ProfileCode.HasValue)
                    query = query.Where(p => p.ProfileCode == filter.ProfileCode.Value);

                if (filter.MenuId.HasValue)
                    query = query.Where(p => p.MenuId == filter.MenuId.Value);

                if (!string.IsNullOrWhiteSpace(filter.ActionType))
                    query = query.Where(p => p.ActionType == filter.ActionType);

                // Date range: inclusive day range without using .Date on the column
                if (filter.RequestedFrom.HasValue)
                {
                    var from = filter.RequestedFrom.Value.Date;            // 00:00
                    query = query.Where(p => p.CreatedAt >= from);
                }
                if (filter.RequestedTo.HasValue)
                {
                    var toExclusive = filter.RequestedTo.Value.Date.AddDays(1); // next day 00:00
                    query = query.Where(p => p.CreatedAt < toExclusive);
                }
            }

            return await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }



    }
}
