using backend.Data;
using backend.Models;
using backend.Models.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace backend.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<UserService> _logger;
        private readonly IEmailService _emailService;

        public UserService(UserManager<User> userManager, RoleManager<IdentityRole> roleManager, ApplicationDbContext context, ILogger<UserService> logger, IEmailService emailService)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _logger = logger;
            _emailService = emailService;
        }

        public async Task<List<UserDto>> GetAllUsersAsync()
        {
            try
            {
                var users = await _context.Users
                    .Where(u => u.IsActive)
                    .OrderBy(u => u.FirstName)
                    .ToListAsync();

                var userDtos = new List<UserDto>();

                foreach (var user in users)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    userDtos.Add(new UserDto
                    {
                        Id = user.Id,
                        Email = user.Email!,
                        FirstName = user.FirstName,
                        LastName = user.LastName,
                        Role = roles.FirstOrDefault() ?? "Employee",
                        Department = user.Department,
                        ManagerName = user.ManagerName,
                        Status = user.IsActive ? "Active" : "Inactive",
                        CreatedAt = user.CreatedAt,
                        LastLoginAt = user.LastLoginAt
                    });
                }

                return userDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all users");
                throw;
            }
        }

        public async Task<CreateUserResponseDto> CreateUserAsync(CreateUserDto createUserDto, string createdBy)
        {
            try
            {
                _logger.LogInformation($"Creating new user: {createUserDto.Email} by {createdBy}");

                // Validate role exists
                if (!await _roleManager.RoleExistsAsync(createUserDto.Role))
                {
                    return new CreateUserResponseDto
                    {
                        Success = false,
                        Message = "Invalid role specified",
                        Errors = new List<string> { $"Role '{createUserDto.Role}' does not exist" }
                    };
                }

                // Check if user already exists
                var existingUser = await _userManager.FindByEmailAsync(createUserDto.Email);
                if (existingUser != null)
                {
                    return new CreateUserResponseDto
                    {
                        Success = false,
                        Message = "User with this email already exists",
                        Errors = new List<string> { "Email address is already in use" }
                    };
                }

                // Set default department for Admin users if not provided
                var department = string.IsNullOrWhiteSpace(createUserDto.Department) && createUserDto.Role == "Admin" 
                    ? "IT" 
                    : createUserDto.Department;

                // Create new user instance
                var user = new User
                {
                    Id = await GenerateNewUserIdAsync(createUserDto.Role), // Assign generated ID
                    UserName = createUserDto.Email,
                    Email = createUserDto.Email,
                    FirstName = createUserDto.FirstName,
                    LastName = createUserDto.LastName,
                    Department = department,
                    ManagerName = createUserDto.ManagerName,
                    EmailConfirmed = true,
                    IsActive = createUserDto.IsActive,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = createdBy
                };

                // Create user with hashed password (ASP.NET Identity handles hashing)
                var result = await _userManager.CreateAsync(user, createUserDto.Password);

                if (!result.Succeeded)
                {
                    var errors = result.Errors.Select(e => e.Description).ToList();
                    _logger.LogError($"Failed to create user {createUserDto.Email}: {string.Join(", ", errors)}");

                    return new CreateUserResponseDto
                    {
                        Success = false,
                        Message = "Failed to create user",
                        Errors = errors
                    };
                }

                // Assign role to user
                var roleResult = await _userManager.AddToRoleAsync(user, createUserDto.Role);
                if (!roleResult.Succeeded)
                {
                    // If role assignment fails, delete the user to maintain consistency
                    await _userManager.DeleteAsync(user);
                    var roleErrors = roleResult.Errors.Select(e => e.Description).ToList();

                    _logger.LogError($"Failed to assign role to user {createUserDto.Email}: {string.Join(", ", roleErrors)}");

                    return new CreateUserResponseDto
                    {
                        Success = false,
                        Message = "Failed to assign role to user",
                        Errors = roleErrors
                    };
                }

                // Send email to the new user
                var emailSubject = "Welcome to TravelDesk!";
                var emailMessage = $"Hello {createUserDto.FirstName},<br><br>Your account has been created successfully.<br>Your username is: {createUserDto.Email}<br>Your password is: {createUserDto.Password}<br><br>Thank you,The TravelDesk Team";
                await _emailService.SendEmailAsync(createUserDto.Email, emailSubject, emailMessage);

                _logger.LogInformation($"User created successfully: {createUserDto.Email} with role {createUserDto.Role}");

                // Return success response
                return new CreateUserResponseDto
                {
                    Success = true,
                    Message = "User created successfully",
                    User = new UserDto
                    {
                        Id = user.Id,
                        Email = user.Email,
                        FirstName = user.FirstName,
                        LastName = user.LastName,
                        Role = createUserDto.Role,
                        Department = user.Department,
                        ManagerName = user.ManagerName,
                        Status = user.IsActive ? "Active" : "Inactive",
                        CreatedAt = user.CreatedAt
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error creating user {createUserDto.Email}");
                return new CreateUserResponseDto
                {
                    Success = false,
                    Message = "An unexpected error occurred while creating the user",
                    Errors = new List<string> { ex.Message }
                };
            }
        }

        public async Task<UserDto?> GetUserByIdAsync(string userId)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsActive);
                if (user == null) return null;

                var roles = await _userManager.GetRolesAsync(user);
                return new UserDto
                {
                    Id = user.Id,
                    Email = user.Email!,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Role = roles.FirstOrDefault() ?? "Employee",
                    Department = user.Department,
                    ManagerName = user.ManagerName,
                    Status = user.IsActive ? "Active" : "Inactive",
                    CreatedAt = user.CreatedAt,
                    LastLoginAt = user.LastLoginAt
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving user {userId}");
                throw;
            }
        }

        public async Task<bool> UpdateUserAsync(string userId, UpdateUserDto updateUserDto, string modifiedBy)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null) return false;

                // Update user properties
                user.FirstName = updateUserDto.FirstName;
                user.LastName = updateUserDto.LastName;
                user.Department = updateUserDto.Department;
                user.ManagerName = updateUserDto.ManagerName;
                user.IsActive = updateUserDto.IsActive;
                user.ModifiedAt = DateTime.UtcNow;
                user.ModifiedBy = modifiedBy;

                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded) return false;

                // Update role if changed
                var currentRoles = await _userManager.GetRolesAsync(user);
                if (currentRoles.FirstOrDefault() != updateUserDto.Role)
                {
                    await _userManager.RemoveFromRolesAsync(user, currentRoles);
                    await _userManager.AddToRoleAsync(user, updateUserDto.Role);
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating user {userId}");
                return false;
            }
        }

        public async Task<bool> DeactivateUserAsync(string userId, string modifiedBy)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (user == null) return false;

                user.IsActive = false;
                user.ModifiedAt = DateTime.UtcNow;
                user.ModifiedBy = modifiedBy;

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deactivating user {userId}");
                return false;
            }
        }

        public async Task<bool> ActivateUserAsync(string userId, string modifiedBy)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (user == null) return false;

                user.IsActive = true;
                user.ModifiedAt = DateTime.UtcNow;
                user.ModifiedBy = modifiedBy;

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error activating user {userId}");
                return false;
            }
        }

        public async Task<List<string>> GetAvailableRolesAsync()
        {
            return await _roleManager.Roles.Select(r => r.Name!).ToListAsync();
        }

        public async Task<List<string>> GetDepartmentsAsync()
        {
            return await _context.Users
                .Where(u => u.IsActive)
                .Select(u => u.Department)
                .Distinct()
                .ToListAsync();
        }

        public async Task<IEnumerable<UserDto>> GetUsersInRoleAsync(string roleName)
        {
            var usersInRole = await _userManager.GetUsersInRoleAsync(roleName);
            var userDtos = new List<UserDto>();

            foreach (var user in usersInRole)
            {
                userDtos.Add(new UserDto
                {
                    Id = user.Id,
                    Email = user.Email!,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Role = roleName,
                    Department = user.Department,
                    ManagerName = user.ManagerName,
                    Status = user.IsActive ? "Active" : "Inactive",
                    CreatedAt = user.CreatedAt,
                    LastLoginAt = user.LastLoginAt
                });
            }

            return userDtos;
        }

        public async Task<IEnumerable<UserDto>> GetManagersByDepartmentAsync(string departmentName)
        {
            var managers = await _userManager.GetUsersInRoleAsync("Manager");

            if (!string.IsNullOrEmpty(departmentName) && departmentName != "All Departments")
            {
                managers = managers.Where(m => m.Department == departmentName).ToList();
            }

            var managerDtos = new List<UserDto>();
            foreach (var manager in managers)
            {
                managerDtos.Add(new UserDto
                {
                    Id = manager.Id,
                    Email = manager.Email!,
                    FirstName = manager.FirstName,
                    LastName = manager.LastName,
                    Role = "Manager",
                    Department = manager.Department,
                    ManagerName = manager.ManagerName, // Managers can have managers too
                    Status = manager.IsActive ? "Active" : "Inactive",
                    CreatedAt = manager.CreatedAt,
                    LastLoginAt = manager.LastLoginAt
                });
            }
            return managerDtos;
        }

        private async Task<string> GenerateNewUserIdAsync(string role)
        {
            var prefix = role.ToUpper() switch
            {
                "EMPLOYEE" => "EMP",
                "MANAGER" => "MGR",
                "TRAVEL ADMIN" => "TAD",
                "ADMIN" => "ADM",
                _ => "USR"
            };

            var lastUser = await _context.Users
                .Where(u => u.Id.StartsWith(prefix))
                .OrderByDescending(u => u.Id)
                .FirstOrDefaultAsync();

            var lastNumber = 0;
            if (lastUser != null)
            {
                var numberPart = lastUser.Id.Substring(prefix.Length);
                int.TryParse(numberPart, out lastNumber);
            }

            return $"{prefix}{(lastNumber + 1):D3}";
        }
    }
}
