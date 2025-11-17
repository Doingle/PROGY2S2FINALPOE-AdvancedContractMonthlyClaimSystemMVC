using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Models;

namespace ST10434135_PROG6212_POE.Services
{
    //-------------------------------------------------------------------------------------------------------
    //authentication service for user login validation and password management
    public class AuthenticationService
    {
        private readonly ApplicationDbContext _context;

        //-------------------------------------------------------------------------------------------------------
        //constructor initializes authentication service with database context
        public AuthenticationService(ApplicationDbContext context)
        {
            _context = context;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method authenticates user credentials and returns user object if valid
        public async Task<User?> AuthenticateAsync(string username, string password)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower() && u.IsActive);

            if (user == null || !VerifyPassword(password, user.PasswordHash))
                return null;

            return user;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method creates a new user account with role assignment and validation
        public async Task<bool> CreateUserAsync(UserRegistrationViewModel model)
        {
            // Check if username already exists
            if (await _context.Users.AnyAsync(u => u.Username.ToLower() == model.Username.ToLower()))
                return false;

            // Check if email already exists
            if (await _context.Users.AnyAsync(u => u.Email.ToLower() == model.Email.ToLower()))
                return false;

            var user = new User
            {
                Username = model.Username,
                FullName = model.FullName,
                Email = model.Email,
                Role = model.Role,
                HourlyRate = model.Role == UserRole.Lecturer ? model.HourlyRate : 0,
                PasswordHash = HashPassword(model.Password),
                IsActive = true,
                CreatedDate = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return true;
        }

        //-------------------------------------------------------------------------------------------------------
        //this method initializes default system users on application startup
        public async Task InitializeDefaultUsersAsync()
        {
            // Create HR user if it doesn't exist
            if (!await _context.Users.AnyAsync(u => u.Username == "hr"))
            {
                var hrUser = new User
                {
                    Username = "hr",
                    FullName = "HR Administrator",
                    Email = "hr@university.com",
                    Role = UserRole.HR,
                    PasswordHash = HashPassword("hr123"),

                    IsActive = true
                };

                _context.Users.Add(hrUser);
            }

            // Create sample users with updated names if they don't exist
            var defaultUsers = new[]
            {
                new { Username = "dylan", FullName = "Dylan Jurgens", Email = "dylan@university.com", Role = UserRole.Lecturer, Rate = 450m },
                new { Username = "kim", FullName = "Kim Norton", Email = "kim@university.com", Role = UserRole.Coordinator, Rate = 0m },
                new { Username = "nigel", FullName = "Nigel Norton", Email = "nigel@university.com", Role = UserRole.Manager, Rate = 0m }
            };

            foreach (var defaultUser in defaultUsers)
            {
                if (!await _context.Users.AnyAsync(u => u.Username == defaultUser.Username))
                {
                    var user = new User
                    {
                        Username = defaultUser.Username,
                        FullName = defaultUser.FullName,
                        Email = defaultUser.Email,
                        Role = defaultUser.Role,
                        HourlyRate = defaultUser.Rate,
                        PasswordHash = HashPassword("12345"),
                        IsActive = true
                    };

                    _context.Users.Add(user);
                }
            }

            await _context.SaveChangesAsync();
        }

        //-------------------------------------------------------------------------------------------------------
        //this method hashes passwords using SHA256 with salt for security
        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password + "SALT"));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        //-------------------------------------------------------------------------------------------------------
        //this method verifies password against stored hash during login
        private bool VerifyPassword(string password, string hash)
        {
            return HashPassword(password) == hash;
        }
    }
}

//----------------------------------------------------------------------EOF----------------------------------------------------------------------