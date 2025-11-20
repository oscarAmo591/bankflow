using BankFlow.Data;
using BankFlow.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace BankFlow.Services
{
    public class ProfileService : IProfileService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ProfileService> _logger;

        public ProfileService(ApplicationDbContext context, ILogger<ProfileService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<int> CalculateNextProfileCodeAsync()
        {
            try
            {
                // Find max existing code and increment. Using 1 as the starting default if empty.
                var maxCode = await _context.Profiles
                    .Select(p => (int?)p.ProfileCode)
                    .MaxAsync();

                return maxCode.HasValue ? maxCode.Value + 1 : 1;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating next ProfileCode.");
                return 999;
            }
        }

        public async Task<List<Profile>> GetProfilesAsync()
        {
            // Only fetch active profiles (assuming ProfileStat = 1 is Active)
            return await _context.Profiles
                .Where(p => p.ProfileStat == 1)
                .OrderBy(p => p.ProfileCode)
                .ToListAsync();
        }

        public async Task<Profile> GetProfileByCodeAsync(int profileCode)
        {
            return await _context.Profiles.FirstOrDefaultAsync(p => p.ProfileCode == profileCode);
        }

        public async Task<Profile> GetProfileByIdAsync(int id)
        {
            return await _context.Profiles.FindAsync(id);
        }

        // Creates a PENDING action for a new Profile
        public async Task<bool> CreateProfileAsync(Profile profile, int createdBy)
        {
            try
            {
                var pendingAction = new PendingProfileAction
                {
                    ActionType = "CREATE",
                    ProfileData = JsonSerializer.Serialize(profile),
                    CurrentData = null,
                    CreatedBy = createdBy,
                    CreatedDate = DateTime.Now,
                    Status = "PENDING"
                };

                _context.PendingProfileActions.Add(pendingAction);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating pending action for new profile: {ProfileName}", profile.ProfileName);
                return false;
            }
        }

        // Creates a PENDING action for an existing Profile update
        public async Task<bool> UpdateProfileAsync(Profile profile, int updatedBy)
        {
            try
            {
                var currentProfile = await _context.Profiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == profile.Id);
                if (currentProfile == null) return false;

                var pendingAction = new PendingProfileAction
                {
                    ActionType = "UPDATE",
                    ProfileData = JsonSerializer.Serialize(profile), // The proposed new data
                    CurrentData = JsonSerializer.Serialize(currentProfile), // The current live data
                    CreatedBy = updatedBy,
                    CreatedDate = DateTime.Now,
                    Status = "PENDING"
                };

                _context.PendingProfileActions.Add(pendingAction);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating pending action for profile update: {ProfileId}", profile.Id);
                return false;
            }
        }

        // Creates a PENDING action to mark a Profile for deletion (ProfileStat = 5)
        public async Task<bool> DeleteProfileAsync(int profileId, int deletedBy)
        {
            var profileToMark = await GetProfileByIdAsync(profileId);
            if (profileToMark == null) return false;

            // Clone the profile and set the status to 5 (Deleted/Marked for deletion)
            var deletedProfile = new Profile
            {
                Id = profileToMark.Id,
                ProfileCode = profileToMark.ProfileCode,
                ProfileName = profileToMark.ProfileName,
                Descr = profileToMark.Descr,
                GroupMail = profileToMark.GroupMail,
                CreateDate = profileToMark.CreateDate,
                ProfileStat = 5, // Status for deletion/inactive
                CreatedBy = profileToMark.CreatedBy
            };

            // This re-uses the UpdateProfileAsync logic to create the pending action
            return await UpdateProfileAsync(deletedProfile, deletedBy);
        }

        public async Task<List<PendingProfileAction>> GetPendingProfileActionsAsync()
        {
            return await _context.PendingProfileActions
                .Where(a => a.Status == "PENDING")
                .OrderBy(a => a.CreatedDate)
                .ToListAsync();
        }

        public async Task<bool> ApproveProfileActionAsync(int actionId, int approvedBy)
        {
            var action = await _context.PendingProfileActions.FindAsync(actionId);
            if (action == null || action.Status != "PENDING") return false;

            try
            {
                var profileData = JsonSerializer.Deserialize<Profile>(action.ProfileData);

                if (action.ActionType == "CREATE")
                {
                    // For CREATE, just add the new profile
                    _context.Profiles.Add(profileData);
                }
                else if (action.ActionType == "UPDATE")
                {
                    // For UPDATE/DELETE REQUEST (which is an update to ProfileStat), apply changes
                    var existingProfile = await _context.Profiles.FindAsync(profileData.Id);
                    if (existingProfile != null)
                    {
                        // Update all fields from the approved data
                        _context.Entry(existingProfile).CurrentValues.SetValues(profileData);
                    }
                    else if (profileData.ProfileStat != 5)
                    {
                        // Log a warning or error if a non-deletion update is approved for a non-existent profile
                        _logger.LogError("Approved UPDATE action for profile ID {ProfileId} failed: Profile not found.", profileData.Id);
                        return false;
                    }
                }

                // Finalize the action entry
                action.Status = "APPROVED";
                action.ApprovedBy = approvedBy;
                action.ApprovedDate = DateTime.Now;

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving profile action: {ActionId}", actionId);
                return false;
            }
        }

        public async Task<bool> RejectProfileActionAsync(int actionId, int rejectedBy, string reason)
        {
            var action = await _context.PendingProfileActions.FindAsync(actionId);
            if (action == null || action.Status != "PENDING") return false;

            try
            {
                action.Status = "REJECTED";
                action.ApprovedBy = rejectedBy;
                action.ApprovedDate = DateTime.Now;
                action.RejectionReason = reason;

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting profile action: {ActionId}", actionId);
                return false;
            }
        }
    }
}