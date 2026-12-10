using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using Infra;
using LinqToDB;
using Service.RequestDtos;
using Service.Security;

namespace Service;

public class UserService(
    MyDatabaseConnection db,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    WorkingScheduleService workingScheduleService,
    HolidayAccountService holidayAccountService)
{
    public LoginResponseDto? Login(LoginRequestDto loginRequestDto)
    {
        var user = db.Users
            .FirstOrDefault(u => u.Username == loginRequestDto.Username);
        
        if (user == null)
            return null;

        bool passwordIsValid = passwordHasher.VerifyHashedPassword(
            loginRequestDto.Password,
            user.PasswordHash);
        
        if (!passwordIsValid)
            return null;

        return new LoginResponseDto
        {
            Token = tokenService.CreateToken(user),
            User = new UserDto(user)
        };
    }

    public UserDto? GetById(string userId)
    {
        var user = db.Users
            .FirstOrDefault(u => u.UserId == userId);

        return user is null
            ? null
            : new UserDto(user);
    }

    public PagedUsersDto GetUsers(string? search, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.Username.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term));
        }

        var totalCount = query.Count();
        var totalPages = Math.Max(1, (totalCount + pageSize - 1) / pageSize);
        page = Math.Min(page, totalPages);

        var users = query
            .OrderBy(u => u.Username)
            .ThenBy(u => u.UserId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserDto(u))
            .ToList();

        return new PagedUsersDto(users, totalCount, page, pageSize);
    }
    
    public List<UserDto> GetEmployees()
    {
        return db.Users
            .Where(u => u.Role == UserRoles.Employee)
            .OrderBy(u => u.Username)
            .Select(u => new UserDto(u))
            .ToList();
    }

    public UserDto CreateUser(CreateUserRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username))
            throw new ValidationException("Username is required");
        
        string email = ValidateEmail(dto.Email);

        if (db.Users.Any(u => u.Email != null && u.Email.ToLower() == email))
            throw new ValidationException("Email already exists");

        if (string.IsNullOrWhiteSpace(dto.Password))
            throw new ValidationException("Password is required");

        if (db.Users.Any(u => u.Username == dto.Username))
            throw new ValidationException("Username already exists");

        string passwordHash = passwordHasher.HashAndSaltPassword(dto.Password);
        
        if (dto.WorkingSchedule is null)
            throw new ValidationException("WorkingSchedule is required");
        
        var user = new User()
        {
            UserId = Guid.NewGuid().ToString(),
            Username = dto.Username,
            Email = email,
            PasswordHash = passwordHash,
            Role = UserRoles.Employee
        };
        
        using var transaction = db.BeginTransaction();
        
        db.Insert(user);

        workingScheduleService.CreateSchedule(
            user.UserId,
            dto.WorkingSchedule);
        
        holidayAccountService.EnsureAccountsForDate(
            user.UserId,
            dto.WorkingSchedule.ValidFrom);
        
        transaction.Commit();
        
        return new UserDto(user);
    }

    public UserDto UpdateUser(
        string id,
        UpdateUserRequestDto dto)
    {
        var user = db.Users
            .FirstOrDefault(u => u.UserId == id);

        if (user is null)
            throw new ValidationException("User not found");
        
        if (user.Role != UserRoles.Employee)
            throw new ValidationException("Only Employee accounts can be updated or deleted");

        if (string.IsNullOrWhiteSpace(dto.Username))
            throw new ValidationException("Username is required");

        if (db.Users.Any(u => u.Username == dto.Username && u.UserId != id))
            throw new ValidationException("Username already exists");

        user.Username = dto.Username;

        string email = ValidateEmail(dto.Email);
        
        if (db.Users.Any(u => 
                u.Email != null && 
                u.Email.ToLower() == email &&
                u.UserId != id))
            throw new ValidationException("Email already exists");

        user.Email = email;
        
        // Only update password if a new one was provided
        if (!string.IsNullOrWhiteSpace(dto.Password))
        {
            user.PasswordHash = passwordHasher.HashAndSaltPassword(dto.Password);
        }

        db.Update(user);
        return new UserDto(user);
    }

    public void DeleteUser(string id)
    {
        var user = db.Users
            .FirstOrDefault(u => u.UserId == id);

        if (user is null)
            throw new ValidationException("User not found");
        
        if (user.Role != UserRoles.Employee)
            throw new ValidationException("Only Employee accounts can be updated or deleted");
        
        var accountIds = db.HolidayAccounts
            .Where(a => a.UserId == id)
            .Select(a => a.HolidayAccountId)
            .ToList();

        if (db.HolidayAccountEntries.Any(e => accountIds.Contains(e.HolidayAccountId)))
        {
            throw new ValidationException("Cannot delete an employee with holiday account history");
        }
        
        using var transaction = db.BeginTransaction();

        db.HolidayAccounts
            .Where(a => a.UserId == id)
            .Delete();
        
        db.WorkingSchedules
            .Where(s => s.UserId == id)
            .Delete();

        db.Delete(user);
        
        transaction.Commit();
    }

    private static string ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ValidationException("Email is required");

        email = email.Trim();

        try
        {
            var address = new MailAddress(email);

            if (!address.Address.Equals(email, StringComparison.OrdinalIgnoreCase) ||
                !address.Host.Equals("businessesbjerg.com", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException(
                    "Email must belong to @businessesbjerg.com");
            }
        }
        catch (FormatException)
        {
            throw new ValidationException("Invalid email format");
        }

        return email.ToLowerInvariant();
    }
}