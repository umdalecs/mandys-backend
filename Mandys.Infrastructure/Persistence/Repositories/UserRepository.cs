using Mandys.Application.Services;
using Mandys.Application.Services.Interfaces;
using Mandys.Domain;
using Mandys.Infrastructure.Persistence.Mappers;
using Microsoft.EntityFrameworkCore;

namespace Mandys.Infrastructure.Persistence.Repositories;

public class UserRepository(ApplicationDbContext db) : IUserRepository
{
    public async Task<User?> GetByIdAsync(int id)
    {
        var record = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        return record?.ToDomain();
    }

    public async Task<User?> FindByEmailAsync(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var record = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalized);
        return record?.ToDomain();
    }

    public Task<bool> ExistsByEmailAsync(string email, int? excludingId = null)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return excludingId.HasValue
            ? db.Users.AnyAsync(u => u.Id != excludingId && u.Email.ToLower() == normalized)
            : db.Users.AnyAsync(u => u.Email.ToLower() == normalized);
    }

    public async Task<(int TotalCount, IReadOnlyList<User> Items)> SearchAsync(
        string? search, string? role, int page, int pageSize, string? orderBy = null, string? email = null)
    {
        var query = db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u =>
                u.FirstName.ToLower().Contains(term) ||
                u.FatherLastName.ToLower().Contains(term) ||
                (u.MotherLastName != null && u.MotherLastName.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            var emailFilter = email.Trim().ToLower();
            query = query.Where(u => u.Email.ToLower().Contains(emailFilter));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            var roleFilter = role.Trim().ToLower();
            query = query.Where(u => u.Role.ToLower() == roleFilter);
        }

        var totalCount = await query.CountAsync();

        var keys = OrderByParser.Parse<UserSortField>(orderBy)
            .Select(k => (k.Field.Selector(), k.Descending))
            .ToList();

        var items = await query
            .ApplyOrdering(keys, u => u.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (totalCount, items.Select(r => r.ToDomain()).ToList());
    }

    public async Task<IReadOnlyList<User>> GetByBranchAndRoleAsync(int branchId, string role)
    {
        var roleFilter = Roles.Normalize(role).ToLower();
        var records = await db.Users
            .AsNoTracking()
            .Where(u => u.BranchId == branchId && u.Role.ToLower() == roleFilter)
            .OrderBy(u => u.Id)
            .ToListAsync();

        return records.Select(r => r.ToDomain()).ToList();
    }

    public async Task<User> AddAsync(User user)
    {
        var record = user.ToRecord();
        db.Users.Add(record);
        await db.SaveChangesAsync();
        return record.ToDomain();
    }

    public async Task UpdateAsync(User user)
    {
        // Update the tracked record so the identity key and audit columns
        // are preserved.
        var record = await db.Users.FirstOrDefaultAsync(u => u.Id == user.ID);
        if (record is null)
        {
            throw ServiceException.NotFound($"No se encontró el usuario con ID '{user.ID}'.");
        }

        record.FirstName = user.FirstName;
        record.FatherLastName = user.FatherLastName;
        record.MotherLastName = user.MotherLastName;
        record.Email = user.Email;
        record.PasswordHash = user.PasswordHash;
        record.Role = user.Role;
        record.BranchId = user.BranchId;
        record.Points = user.Points;

        await db.SaveChangesAsync();
    }

    public async Task<bool> RemoveAsync(int id)
    {
        var record = await db.Users.FindAsync(id);
        if (record is null)
        {
            return false;
        }

        db.Users.Remove(record);
        await db.SaveChangesAsync();
        return true;
    }
}
