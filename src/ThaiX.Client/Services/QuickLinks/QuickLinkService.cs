using System.Net.Http.Json;
using ThaiX.Client.Models.QuickLinks;

namespace ThaiX.Client.Services.QuickLinks;

public sealed class QuickLinkService(HttpClient http) : IQuickLinkService
{
    public async Task<IReadOnlyList<QuickLinkDto>> GetPublicAsync(CancellationToken cancellationToken = default) =>
        await GetAsync("api/quick-links", cancellationToken);

    public async Task<IReadOnlyList<QuickLinkDto>> GetAdminAsync(CancellationToken cancellationToken = default) =>
        await GetAsync("api/quick-links/admin", cancellationToken);

    public async Task SaveAsync(Guid? id, QuickLinkInput input, CancellationToken cancellationToken = default)
    {
        using var response = id is null
            ? await http.PostAsJsonAsync("api/quick-links", input, cancellationToken)
            : await http.PutAsJsonAsync($"api/quick-links/{id}", input, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task ReorderAsync(IReadOnlyList<Guid> orderedIds, CancellationToken cancellationToken = default)
    {
        using var response = await http.PutAsJsonAsync("api/quick-links/reorder", new { orderedIds }, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await http.DeleteAsync($"api/quick-links/{id}", cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private async Task<IReadOnlyList<QuickLinkDto>> GetAsync(string url, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<QuickLinkDto>>(cancellationToken) ?? [];
    }
}