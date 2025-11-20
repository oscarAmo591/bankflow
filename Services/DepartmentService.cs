using BankFlow.Data;
using BankFlow.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json; // Used for serialization

namespace BankFlow.Services
{
    public class DepartmentService : IDepartmentService
    {
        private readonly ApplicationDbContext _context;

        public DepartmentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Department>> GetDepartmentsAsync()
        {
            // Returns all active departments (Status != 5 for soft-deleted/disabled)
            return await _context.Departments
                .Where(d => d.Status != 5)
                .OrderBy(d => d.DepartmentName)
                .ToListAsync() ?? new List<Department>();
        }

        public async Task<Department> GetDepartmentByIdAsync(int id)
        {
            return await _context.Departments.FindAsync(id);
        }

        public async Task<List<PendingDepartmentAction>> GetPendingDepartmentActionsAsync()
        {
            // Returns only actions with PENDING status
            return await _context.PendingDepartmentActions
                .Where(a => a.Status == "PENDING")
                .OrderBy(a => a.CreatedDate)
                .ToListAsync() ?? new List<PendingDepartmentAction>();
        }

        public async Task<int> CalculateNextDepartmentCodeAsync()
        {
            // Logic to calculate the next sequential code number (similar to ProfileService)
            // Assuming your DepartmentCode is e.g. "HR001" and you need to parse/calculate the next number.
            // For simplicity, this returns a placeholder or a count.
            // A common pattern is to find the max ID and increment, or find the max code number.
            return (await _context.Departments.MaxAsync(d => (int?)d.Id) ?? 0) + 1;
        }

        // The remaining CRUD/Approval methods must be implemented here, mirroring the ProfileService logic
        public Task<bool> CreateDepartmentAsync(Department department, int createdBy) => throw new NotImplementedException();
        public Task<bool> UpdateDepartmentAsync(Department department, int updatedBy) => throw new NotImplementedException();
        public Task<bool> DeleteDepartmentAsync(int departmentId, int deletedBy) => throw new NotImplementedException();
        public Task<bool> ApproveDepartmentActionAsync(int actionId, int approvedBy) => throw new NotImplementedException();
        public Task<bool> RejectDepartmentActionAsync(int actionId, int rejectedBy, string rejectionReason) => throw new NotImplementedException();
    }
}