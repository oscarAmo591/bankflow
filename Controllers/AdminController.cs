using BankFlow.Data;
using BankFlow.Models;
using BankFlow.Services;
using BankFlow.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace BankFlow.Controllers
{
    [Authorize]
    [Route("admin")]
    public class AdminController : Controller
    {
        private readonly IUserService _userService;
        private readonly ILogger<AdminController> _logger;
        private readonly ApplicationDbContext _context;
        private readonly IProfileService _profileService;
        private readonly IDepartmentService _departmentService;
        public AdminController(IUserService userService, ILogger<AdminController> logger, ApplicationDbContext context, IProfileService profileService, IDepartmentService departmentService)
        {
            _userService = userService;
            _logger = logger;
            _context = context;
            _profileService = profileService;
            _departmentService = departmentService;
        }

        // ----------------------------------------------------------------------
        // User Management Actions (Existing Logic)
        // ----------------------------------------------------------------------

        // Main User Management Page with Tabs
        [HttpGet("")]
        [HttpGet("users")]
        public async Task<IActionResult> Index()
        {
            var viewModel = new UserManagementIndexViewModel();

            try
            {
                // --- 1. Fetch Active User Data ---
                viewModel.ActiveUsers = await _context.Users
                    .AsNoTracking()
                    .Include(u => u.Profile)
                    .Include(u => u.Department)
                    .Where(u => u.UserStat != 5)
                    .OrderBy(u => u.UserName)
                    .ToListAsync();

                // --- 2. Fetch Pending Actions ---
                viewModel.PendingActions = await _userService.GetPendingUserActionsAsync();

                // --- 3. Calculate and Assign Next User Code ---
                viewModel.NextUserCode = (await _userService.CalculateNextUserCodeAsync()).ToString();

                // --- 4. Fetch Dropdown Data ---
                viewModel.Profiles = await GetProfilesForDropdownAsync();
                viewModel.Departments = await GetDepartmentsForDropdownAsync();

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading User Management Index page.");
                TempData["Error"] = "An error occurred while loading user data.";
                return View(viewModel);
            }
        }

        [HttpPost("update-user")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUser([FromForm] UserEditViewModel model)
        {
            //if (!ModelState.IsValid)
            //{
            //    TempData["Error"] = "Update failed: Invalid data submitted.";
            //    return RedirectToAction("Index");
            //}

            try
            {
                var createdBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

                // Map UserEditViewModel to User
                var userToUpdate = new User
                {
                    Id = model.Id,
                    UserCode = int.TryParse(model.UserCode, out var code) ? code : 0,
                    UserName = model.UserName,
                    FullNames = model.FullNames,
                    PhoneNo = model.PhoneNo,
                    Email = model.Email,
                    ProfileCode = model.ProfileCode,
                    DepartmentId = model.DepartmentId,
                    UserStat = model.UserStat
                };

                var result = await _userService.UpdateUserAsync(userToUpdate, createdBy);

                if (result)
                {
                    TempData["Success"] = $"User update request for {model.UserName} submitted for approval.";
                }
                else
                {
                    TempData["Error"] = "Failed to submit user update request.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting user update request for {Username}", model.UserName);
                TempData["Error"] = "An error occurred while processing the update request.";
            }

            return RedirectToAction("Index");
        }

        // New User Creation: Called from the 'New User' modal form
        [HttpPost("create-user")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(User user)
        {
            try
            {
                var createdBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

                var result = await _userService.CreateUserAsync(user, createdBy);

                if (result)
                {
                    TempData["Success"] = $"User creation request for {user.UserName} submitted for approval.";
                }
                else
                {
                    TempData["Error"] = "Failed to submit user creation request. Username may already exist.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting user creation request for {Username}", user?.UserName);
                TempData["Error"] = "An error occurred while processing the request.";
            }

            return RedirectToAction("Index");
        }
 
        [HttpGet("GetUserById/{id}")]
        public async Task<IActionResult> GetUserById(int id)
        {
            try
            {
                var user = await _userService.GetUserByIdAsync(id);

                if (user == null)
                {
                    return NotFound();
                }

                // Get dropdown data for the edit form
                var profiles = await GetProfilesForDropdownAsync();
                var departments = await GetDepartmentsForDropdownAsync();

                // Return user data along with dropdown options
                var result = new
                {
                    id = user.Id,
                    userCode = user.UserCode.ToString(),
                    userName = user.UserName,
                    fullNames = user.FullNames,
                    email = user.Email,
                    phoneNo = user.PhoneNo,
                    profileCode = user.ProfileCode.ToString(),
                    departmentId = user.DepartmentId?.ToString(),
                    userStat = user.UserStat,
                    profiles = profiles,
                    departments = departments
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching user data for ID: {UserId}", id);
                return StatusCode(500, "Error loading user data");
            }
        }
        [HttpPost("approve-action")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveAction(int actionId)
        {
            try
            {
                var approvedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                var result = await _userService.ApproveUserActionAsync(actionId, approvedBy);

                if (result)
                {
                    TempData["Success"] = "Action approved successfully. User record updated.";
                }
                else
                {
                    TempData["Error"] = "Failed to approve action. It may have already been processed.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving action");
                TempData["Error"] = "An error occurred while approving action.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost("reject-action")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectAction(int actionId, string rejectionReason)
        {
            try
            {
                var rejectedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                var result = await _userService.RejectUserActionAsync(actionId, rejectedBy, rejectionReason);

                if (result)
                {
                    TempData["Success"] = "Action rejected successfully.";
                }
                else
                {
                    TempData["Error"] = "Failed to reject action. Please try again.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting action");
                TempData["Error"] = "An error occurred while rejecting action.";
            }

            return RedirectToAction("Index");
        }

        // Keep the separate PendingActions view for direct access if needed
        [HttpGet("pending-actions")]
        public async Task<IActionResult> PendingActions()
        {
            var pendingActions = await _userService.GetPendingUserActionsAsync();
            return View(pendingActions);
        }

        [HttpPost]
        [Route("delete-user")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser([FromForm] int userId)
        {
            var deletedBy = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            if (userId <= 0)
            {
                TempData["Error"] = "Invalid user ID provided for deletion.";
                return RedirectToAction("Index");
            }

            var success = await _userService.DeleteUserAsync(userId, deletedBy);

            if (success)
            {
                TempData["Success"] = "Delete request submitted successfully! A reviewer must approve this action.";
            }
            else
            {
                TempData["Error"] = "Failed to submit delete request. Please check logs.";
            }

            return RedirectToAction("Index");
        }

        // ----------------------------------------------------------------------
        // Profile Management Actions (New Logic)
        // ----------------------------------------------------------------------

        [HttpGet("profiles")]
        public async Task<IActionResult> Profiles()
        {
            var viewModel = new ProfileManagementIndexViewModel();
            try
            {
                viewModel.ActiveProfiles = await _profileService.GetProfilesAsync() ?? new List<Profile>();
                viewModel.PendingActions = await _profileService.GetPendingProfileActionsAsync() ?? new List<PendingProfileAction>();
                viewModel.NextProfileCode = await _profileService.CalculateNextProfileCodeAsync();
            
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading Profile Management page.");
                TempData["Error"] = "An error occurred while loading profile data.";
            }
            return View(viewModel);
        }

        // API endpoint to fetch a single profile for the Edit modal
        [HttpGet("GetProfileById/{id}")]
        public async Task<IActionResult> GetProfileById(int id)
        {
            var profile = await _profileService.GetProfileByIdAsync(id);

            if (profile == null)
            {
                return NotFound();
            }

            // Return the profile object as JSON
            return Json(profile);
        }

        [HttpPost("CreateProfile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProfile(Profile profile)
        {

            try
            {
                var createdBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                bool success = await _profileService.CreateProfileAsync(profile, createdBy);

                if (success)
                {
                    TempData["Success"] = $"Profile '{profile.ProfileName}' submitted for creation approval.";
                }
                else
                {
                    TempData["Error"] = $"Failed to submit creation request for '{profile.ProfileName}'. Check logs.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to submit profile:.");
                TempData["Error"] = "An error occurred while loading profile data.";
            }
            

            //if (ModelState.IsValid)
            //{
                
            //}
            //else
            //{
            //    TempData["Error"] = "Failed to submit profile: Invalid data provided.";
            //}

            return RedirectToAction(nameof(Profiles));
        }

        [HttpPost("UpdateProfile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(Profile profile)
        {
            

            try
            {
                var updatedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                bool success = await _profileService.UpdateProfileAsync(profile, updatedBy);

                if (success)
                {
                    TempData["Success"] = $"Profile update request for '{profile.ProfileName}' submitted for approval.";
                }
                else
                {
                    TempData["Error"] = $"Failed to submit update request for '{profile.ProfileName}'. Profile may not exist.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to submit profile update: Invalid data provided..");
                TempData["Error"] = "An error occurred while loading profile data.";
            }
            //if (ModelState.IsValid)
            //{
                
            //}
            //else
            //{
            //    TempData["Error"] = "Failed to submit profile update: Invalid data provided.";
            //}

            return RedirectToAction(nameof(Profiles));
        }

        [HttpPost("DeleteProfile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProfile([FromForm] int profileId)
        {
            var deletedBy = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            if (profileId <= 0)
            {
                TempData["Error"] = "Invalid profile ID provided for deletion.";
                return RedirectToAction(nameof(Profiles));
            }

            var success = await _profileService.DeleteProfileAsync(profileId, deletedBy);

            if (success)
            {
                TempData["Success"] = "Delete request for profile submitted for approval.";
            }
            else
            {
                TempData["Error"] = "Failed to submit delete request for profile. Please check logs.";
            }

            return RedirectToAction(nameof(Profiles));
        }

        [HttpPost("ApproveProfileAction")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveProfileAction(int actionId)
        {
            var approvedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            bool success = await _profileService.ApproveProfileActionAsync(actionId, approvedBy);

            if (success)
            {
                TempData["Success"] = "Profile action approved successfully.";
            }
            else
            {
                TempData["Error"] = "Failed to approve profile action. It may no longer be pending.";
            }

            return RedirectToAction(nameof(Profiles));
        }

        [HttpPost("RejectProfileAction")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectProfileAction(int actionId, string rejectionReason)
        {
            var rejectedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            bool success = await _profileService.RejectProfileActionAsync(actionId, rejectedBy, rejectionReason);

            if (success)
            {
                TempData["Success"] = "Profile action rejected successfully.";
            }
            else
            {
                TempData["Error"] = "Failed to reject profile action. It may no longer be pending.";
            }

            return RedirectToAction(nameof(Profiles));
        }


        // ----------------------------------------------------------------------
        // Private Dropdown Helpers
        // ----------------------------------------------------------------------

        private async Task<IEnumerable<SelectListItem>> GetProfilesForDropdownAsync()
        {
            // Assuming your Profile model has a ProfileCode property
            return await _context.Profiles
                .AsNoTracking()
                .OrderBy(p => p.ProfileName)
                .Select(p => new SelectListItem
                {
                    Value = p.ProfileCode.ToString(),
                    Text = p.ProfileName
                })
                .ToListAsync();
        }
        //>>>>
        [HttpGet("departments")]
        public async Task<IActionResult> Departments()
        {
            var viewModel = new DepartmentManagementIndexViewModel();
            try
            {
                viewModel.ActiveDepartments = await _departmentService.GetDepartmentsAsync();
                viewModel.PendingActions = await _departmentService.GetPendingDepartmentActionsAsync();
                viewModel.NextDepartmentCode = await _departmentService.CalculateNextDepartmentCodeAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading Department Management page.");
                TempData["Error"] = "An error occurred while loading department data.";
            }

            return View(viewModel);
        }

        [HttpGet("GetDepartmentById/{id}")]
        public async Task<IActionResult> GetDepartmentById(int id)
        {
            var department = await _departmentService.GetDepartmentByIdAsync(id);
            return department == null ? (IActionResult)NotFound() : Json(department);
        }

        [HttpPost("CreateDepartment")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDepartment(Department department)
        {
            try
            {
                var createdBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                bool success = await _departmentService.CreateDepartmentAsync(department, createdBy);

                string message = success ? $"Department '{department.DepartmentName}' submitted for creation approval." : "Failed to submit creation request. Check logs.";
                TempData[success ? "Success" : "Error"] = message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to submit department creation request.");
                TempData["Error"] = "An error occurred while processing the department creation request.";
            }

            return RedirectToAction(nameof(Departments));
        }

        [HttpPost("UpdateDepartment")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateDepartment(Department department)
        {
            try
            {
                var updatedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                bool success = await _departmentService.UpdateDepartmentAsync(department, updatedBy);

                string message = success ? $"Department update request for '{department.DepartmentName}' submitted for approval." : $"Failed to submit update request for '{department.DepartmentName}'. Department may not exist.";
                TempData[success ? "Success" : "Error"] = message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to submit department update request.");
                TempData["Error"] = "An error occurred while processing the department update request.";
            }

            return RedirectToAction(nameof(Departments));
        }

        [HttpPost("DeleteDepartment")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDepartment([FromForm] int departmentId)
        {
            var deletedBy = Convert.ToInt32(User.FindFirstValue(ClaimTypes.NameIdentifier));

            if (departmentId <= 0)
            {
                TempData["Error"] = "Invalid department ID provided for deletion.";
                return RedirectToAction(nameof(Departments));
            }

            var success = await _departmentService.DeleteDepartmentAsync(departmentId, deletedBy);

            TempData[success ? "Success" : "Error"] = success ? "Delete request for department submitted for approval." : "Failed to submit delete request for department. Please check logs.";

            return RedirectToAction(nameof(Departments));
        }

        [HttpPost("ApproveDepartmentAction")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveDepartmentAction(int actionId)
        {
            var approvedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            bool success = await _departmentService.ApproveDepartmentActionAsync(actionId, approvedBy);

            TempData[success ? "Success" : "Error"] = success ? "Department action approved successfully." : "Failed to approve department action. It may no longer be pending.";

            return RedirectToAction(nameof(Departments));
        }

        [HttpPost("RejectDepartmentAction")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectDepartmentAction(int actionId, string rejectionReason)
        {
            var rejectedBy = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            bool success = await _departmentService.RejectDepartmentActionAsync(actionId, rejectedBy, rejectionReason);

            TempData[success ? "Success" : "Error"] = success ? "Department action rejected successfully." : "Failed to reject department action. It may no longer be pending.";

            return RedirectToAction(nameof(Departments));
        }

        //>>>>
        private async Task<IEnumerable<SelectListItem>> GetDepartmentsForDropdownAsync()
        {
            // Assuming your Department model has Id as the key
            return await _context.Departments
                .AsNoTracking()
                .OrderBy(d => d.DepartmentName)
                .Select(d => new SelectListItem
                {
                    Value = d.Id.ToString(),
                    Text = d.DepartmentName
                })
                .ToListAsync();
        }


    }
}