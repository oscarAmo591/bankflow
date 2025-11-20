using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BankFlow.Data;

namespace BankFlow.Controllers
{
    public class HealthController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HealthController> _logger;

        public HealthController(ApplicationDbContext context, ILogger<HealthController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> CheckDatabase()
        {
            try
            {
                var canConnect = await _context.Database.CanConnectAsync();
                var usersCount = await _context.Users.CountAsync();

                return Json(new
                {
                    DatabaseConnected = canConnect,
                    UsersCount = usersCount,
                    Message = "Database is accessible"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Database health check failed");
                return Json(new
                {
                    DatabaseConnected = false,
                    UsersCount = 0,
                    Message = ex.Message
                });
            }
        }
    }
}