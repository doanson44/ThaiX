using System.Net;
using ThaiX.Client.Models.QuickLinks;

namespace ThaiX.Client.Services.Http.Demo;

public sealed partial class DemoResponseFactory
{
    private async Task<HttpResponseMessage> HandleQuickLinksAsync(
        string method,
        string path,
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (method == "GET" && path.Equals("api/quick-links", StringComparison.OrdinalIgnoreCase))
            return _store.WithLock(() => DemoEnvelope.Json(_store.QuickLinks
                .Where(x => x.IsActive).OrderBy(x => x.SortOrder).ToList()));

        if (method == "GET" && path.Equals("api/quick-links/admin", StringComparison.OrdinalIgnoreCase))
            return _store.WithLock(() => DemoEnvelope.Json(_store.QuickLinks
                .OrderBy(x => x.SortOrder).ToList()));

        if (method == "POST" && path.Equals("api/quick-links", StringComparison.OrdinalIgnoreCase))
        {
            var input = await ReadJsonAsync<QuickLinkInput>(request, cancellationToken);
            if (input is null)
                return DemoEnvelope.Failure("DEMO_QUICK_LINK_INVALID", "A quick link payload is required.");

            return _store.WithLock(() =>
            {
                var sortOrder = _store.QuickLinks.Count == 0 ? 0 : _store.QuickLinks.Max(x => x.SortOrder) + 1;
                var id = Guid.NewGuid();
                _store.QuickLinks.Add(new QuickLinkDto(id, input.Title, input.Url, input.Description, sortOrder, input.IsActive));
                return DemoEnvelope.Json(new { id }, HttpStatusCode.Created);
            });
        }

        if (method == "PUT" && path.Equals("api/quick-links/reorder", StringComparison.OrdinalIgnoreCase))
        {
            var requestBody = await ReadJsonAsync<ReorderRequest>(request, cancellationToken);
            if (requestBody is null)
                return DemoEnvelope.Failure("DEMO_QUICK_LINK_INVALID_ORDER", "An ordered ID list is required.");

            return _store.WithLock(() =>
            {
                var byId = _store.QuickLinks.ToDictionary(x => x.Id);
                if (byId.Count != requestBody.OrderedIds.Count ||
                    requestBody.OrderedIds.Any(id => !byId.ContainsKey(id)))
                    return DemoEnvelope.Failure("DEMO_QUICK_LINK_NOT_FOUND", "The quick link list has changed.", HttpStatusCode.Conflict);

                var reordered = requestBody.OrderedIds.Select((id, index) => byId[id] with { SortOrder = index }).ToList();
                _store.QuickLinks.Clear();
                _store.QuickLinks.AddRange(reordered);
                return DemoEnvelope.Success();
            });
        }

        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 3 && Guid.TryParse(segments[2], out var linkId))
        {
            if (method == "PUT")
            {
                var input = await ReadJsonAsync<QuickLinkInput>(request, cancellationToken);
                if (input is null)
                    return DemoEnvelope.Failure("DEMO_QUICK_LINK_INVALID", "A quick link payload is required.");

                return _store.WithLock(() =>
                {
                    var index = _store.QuickLinks.FindIndex(x => x.Id == linkId);
                    if (index < 0)
                        return DemoEnvelope.Failure("DEMO_QUICK_LINK_NOT_FOUND", "The quick link was not found.", HttpStatusCode.NotFound);

                    var current = _store.QuickLinks[index];
                    _store.QuickLinks[index] = current with
                    {
                        Title = input.Title,
                        Url = input.Url,
                        Description = input.Description,
                        IsActive = input.IsActive
                    };
                    return DemoEnvelope.Success();
                });
            }

            if (method == "DELETE")
            {
                return _store.WithLock(() =>
                {
                    _store.QuickLinks.RemoveAll(x => x.Id == linkId);
                    return DemoEnvelope.Success();
                });
            }
        }

        return DemoEnvelope.Failure("DEMO_QUICK_LINK_ENDPOINT_NOT_FOUND", "The demo quick link endpoint was not found.", HttpStatusCode.NotFound);
    }

    private sealed record ReorderRequest(IReadOnlyList<Guid> OrderedIds);
}