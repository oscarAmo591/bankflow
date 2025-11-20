using System.Collections.Generic;
using System.Threading.Tasks;
using BankFlow.Models;

namespace BankFlow.Services
{
    public interface IProfileService
    {
        Task<int> CalculateNextProfileCodeAsync();
        Task<List<Profile>> GetProfilesAsync();
        Task<Profile> GetProfileByCodeAsync(int profileCode);
        Task<Profile> GetProfileByIdAsync(int id);

        // CRUD operations create pending actions
        Task<bool> CreateProfileAsync(Profile profile, int createdBy);
        Task<bool> UpdateProfileAsync(Profile profile, int updatedBy);
        Task<bool> DeleteProfileAsync(int profileId, int deletedBy); // Creates a deletion request

        // Approval workflow
        Task<List<PendingProfileAction>> GetPendingProfileActionsAsync();
        Task<bool> ApproveProfileActionAsync(int actionId, int approvedBy);
        Task<bool> RejectProfileActionAsync(int actionId, int rejectedBy, string reason);
    }
}