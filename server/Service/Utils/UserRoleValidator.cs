using System.ComponentModel.DataAnnotations;
using Infra;
using Service.Security;

namespace Service.Utils;

public class UserRoleValidator(MyDatabaseConnection db)
{
    public void EnsureEmployee(string userId)
    {
        if (!db.Users.Any(u =>
                u.UserId == userId &&
                u.Role == UserRoles.Employee))
        {
            throw new ValidationException("Employee not found");
        }
    }

    public void EnsureAccountant(string userId)
    {
        if (!db.Users.Any(u =>
                u.UserId == userId &&
                u.Role == UserRoles.Accountant))
        {
            throw new ValidationException("Accountant not found");
        }
    }
    
    // For future-proof, although Admin authorization already handled by API controllers
    public void EnsureAdmin(string userId)
    {
        if (!db.Users.Any(u =>
                u.UserId == userId &&
                u.Role == UserRoles.Admin))
        {
            throw new ValidationException("Admin not found");
        }
    }
}