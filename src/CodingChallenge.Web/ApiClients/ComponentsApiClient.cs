using System.Net.Http.Json;
using CodingChallenge.Web.Dtos;

namespace CodingChallenge.Web.ApiClients;

public class ComponentsApiClient
{
    private readonly HttpClient _httpClient;

    public ComponentsApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>Loads one page. If the page no longer exists, for example after a delete, the last page is returned.</summary>
    public async Task<PagedResult<ComponentDto>> GetPageAsync(int page, int pageSize, string? search = null)
    {
        var result = await RequestPageAsync(page, pageSize, search);
        return result.Page > result.TotalPages
            ? await RequestPageAsync(result.TotalPages, pageSize, search)
            : result;
    }

    public async Task<ComponentDto?> GetByIdAsync(int id)
    {
        var response = await _httpClient.GetAsync($"api/components/{id}");
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<ComponentDto>() : null;
    }

    public async Task<ComponentDto?> CreateAsync(ComponentCreateDto dto)
    {
        var response = await _httpClient.PostAsJsonAsync("api/components", dto);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ComponentDto>();
    }

    public async Task<ComponentDto?> UpdateAsync(int id, ComponentUpdateDto dto)
    {
        var response = await _httpClient.PutAsJsonAsync($"api/components/{id}", dto);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ComponentDto>();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var response = await _httpClient.DeleteAsync($"api/components/{id}");
        return response.IsSuccessStatusCode;
    }

    private async Task<PagedResult<ComponentDto>> RequestPageAsync(int page, int pageSize, string? search)
    {
        var url = $"api/components?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search))
        {
            url += $"&search={Uri.EscapeDataString(search)}";
        }

        return await _httpClient.GetFromJsonAsync<PagedResult<ComponentDto>>(url) ?? new(new(), 1, pageSize, 0);
    }
}
