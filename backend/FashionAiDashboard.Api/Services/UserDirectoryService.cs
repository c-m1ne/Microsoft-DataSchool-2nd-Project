using FashionAiDashboard.Api.Data;
using FashionAiDashboard.Api.Models.Auth;
using Microsoft.EntityFrameworkCore;

namespace FashionAiDashboard.Api.Services;

public class UserDirectoryService : IUserDirectoryService
{
    private readonly FashionAiDbContext _db;

    public UserDirectoryService(FashionAiDbContext db)
    {
        _db = db;
    }

    public async Task UpsertAsync(string objectId, string displayName, string email, string role)
    {
        if (string.IsNullOrEmpty(objectId)) return;

        var now = DateTime.UtcNow;
        var existing = await _db.RegisteredUsers.FirstOrDefaultAsync(u => u.ObjectId == objectId);

        if (existing is null)
        {
            _db.RegisteredUsers.Add(new RegisteredUserRecord
            {
                ObjectId = objectId,
                DisplayName = displayName,
                Email = email,
                Role = role,
                FirstSeenAt = now,
                LastSeenAt = now
            });
        }
        else
        {
            existing.DisplayName = displayName;
            existing.Email = email;
            existing.Role = role;
            existing.LastSeenAt = now;
        }

        await _db.SaveChangesAsync();
    }

    public async Task<List<RegisteredUserDto>> GetAllAsync()
    {
        return await _db.RegisteredUsers
            .AsNoTracking()
            .OrderBy(u => u.DisplayName)
            .Select(u => new RegisteredUserDto
            {
                ObjectId = u.ObjectId,
                DisplayName = u.DisplayName,
                Role = u.Role
            })
            .ToListAsync();
    }
}
