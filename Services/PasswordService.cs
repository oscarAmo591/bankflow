using BankFlow.Models;
using Microsoft.AspNetCore.Identity;

namespace BankFlow.Services
{
    public interface IPasswordService
    {
        string HashPassword(string password);
        bool VerifyPassword(User user, string providedPassword);
    }

    public class PasswordService : IPasswordService
    {
        private readonly IPasswordHasher<User> _passwordHasher;

        public PasswordService(IPasswordHasher<User> passwordHasher)
        {
            _passwordHasher = passwordHasher;
        }

        public string HashPassword(string password)
        {
            var user = new User();
            return _passwordHasher.HashPassword(user, password);
        }

        public bool VerifyPassword(User user, string providedPassword)
        {
            var result = _passwordHasher.VerifyHashedPassword(user, user.Pwd, providedPassword);
            return result != PasswordVerificationResult.Failed;
        }
    }
}