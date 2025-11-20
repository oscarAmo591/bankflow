using BankFlow.Models;

namespace BankFlow.Services
{
    public interface IDepartmentService
    {
        Task<List<Department>> GetDepartmentsAsync();
        Task<Department> GetDepartmentByIdAsync(int id);
        Task<List<PendingDepartmentAction>> GetPendingDepartmentActionsAsync();
        Task<int> CalculateNextDepartmentCodeAsync();
        Task<bool> CreateDepartmentAsync(Department department, int createdBy);
        Task<bool> UpdateDepartmentAsync(Department department, int updatedBy);
        Task<bool> DeleteDepartmentAsync(int departmentId, int deletedBy);
        Task<bool> ApproveDepartmentActionAsync(int actionId, int approvedBy);
        Task<bool> RejectDepartmentActionAsync(int actionId, int rejectedBy, string rejectionReason);
    }
}