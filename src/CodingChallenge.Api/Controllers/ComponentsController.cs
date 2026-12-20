using System.ComponentModel.DataAnnotations;
using CodingChallenge.Api.Domain;
using CodingChallenge.Api.Services;
using CodingChallenge.Api.Services.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace CodingChallenge.Api.Controllers;

[ApiController]
[Route("api/components")]
public class ComponentsController : ControllerBase
{
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 200;
    private const int MaxPage = 1_000_000;

    private readonly IComponentService _componentService;

    public ComponentsController(IComponentService componentService)
    {
        _componentService = componentService;
    }

    /// <summary>Returns one page of Components. Invalid page or pageSize values are rejected with 400.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ComponentDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery, Range(1, MaxPage)] int page = 1,
        [FromQuery, Range(1, MaxPageSize)] int pageSize = DefaultPageSize)
    {
        var components = string.IsNullOrWhiteSpace(search)
            ? await _componentService.GetAllAsync(page, pageSize)
            : await _componentService.SearchAsync(search, page, pageSize);

        return Ok(components);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ComponentDto>> GetById(int id)
    {
        var component = await _componentService.GetByIdAsync(id);
        return component is null ? NotFound() : Ok(component);
    }

    [HttpPost]
    public async Task<ActionResult<ComponentDto>> Create([FromBody] ComponentCreateDto dto)
    {
        var created = await _componentService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ComponentDto>> Update(int id, [FromBody] ComponentUpdateDto dto)
    {
        var updated = await _componentService.UpdateAsync(id, dto);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _componentService.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
