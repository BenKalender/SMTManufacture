using CodingChallenge.Api.Data;
using CodingChallenge.Api.Domain;
using CodingChallenge.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CodingChallenge.Api.Managers;

public interface IComponentManager
{
    /// <summary>Returns one page of all Components. Pages start at 1.</summary>
    Task<PagedResult<Component>> GetAllAsync(int page, int pageSize);
    Task<Component?> GetByIdAsync(int id);

    /// <summary>Returns one page of the Components whose name or description contains the term. Pages start at 1.</summary>
    Task<PagedResult<Component>> SearchAsync(string? term, int page, int pageSize);
    Task<Component> AddAsync(Component component);
    Task<Component?> UpdateAsync(Component component);
    Task<bool> DeleteAsync(int id);

    /// <summary>Returns all Components placed on the given Board.</summary>
    Task<List<Component>> GetByBoardIdAsync(int boardId);
}

public class ComponentManager : IComponentManager
{
    private readonly AppDbContext _context;

    public ComponentManager(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<Component>> GetAllAsync(int page, int pageSize)
    {
        return await ToPageAsync(_context.Components.AsNoTracking(), page, pageSize);
    }

    public async Task<Component?> GetByIdAsync(int id)
    {
        return await _context.Components
            .Include(c => c.BoardComponents).ThenInclude(bc => bc.Board)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<PagedResult<Component>> SearchAsync(string? term, int page, int pageSize)
    {
        var query = _context.Components.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(c => c.Name.Contains(term) || (c.Description != null && c.Description.Contains(term)));
        }

        return await ToPageAsync(query, page, pageSize);
    }

    public async Task<Component> AddAsync(Component component)
    {
        _context.Components.Add(component);
        await _context.SaveChangesAsync();
        return component;
    }

    public async Task<Component?> UpdateAsync(Component component)
    {
        var existing = await _context.Components.FirstOrDefaultAsync(c => c.Id == component.Id);
        if (existing is null)
        {
            return null;
        }

        existing.Name = component.Name;
        existing.Description = component.Description;
        existing.Quantity = component.Quantity;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _context.Components.FirstOrDefaultAsync(c => c.Id == id);
        if (existing is null)
        {
            return false;
        }

        _context.Components.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<Component>> GetByBoardIdAsync(int boardId)
    {
        // Components carry their board links via BoardComponents, so pull the catalog with links attached and match up in-memory.
        var allComponents = await _context.Components
            .Include(c => c.BoardComponents)
            .ToListAsync();

        return allComponents
            .Where(c => c.BoardComponents.Any(bc => bc.BoardId == boardId))
            .ToList();
    }

    private static async Task<PagedResult<Component>> ToPageAsync(IQueryable<Component> query, int page, int pageSize)
    {
        var totalCount = await query.CountAsync();

        // A fixed order is required, otherwise rows could repeat or be missing between pages.
        var items = await query
            .OrderBy(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Component>(items, page, pageSize, totalCount);
    }
}
