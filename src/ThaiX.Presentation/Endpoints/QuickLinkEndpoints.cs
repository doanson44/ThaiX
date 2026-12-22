using MediatR;
using Microsoft.AspNetCore.Mvc;
using ThaiX.Application.Features.QuickLinks.Commands.DeleteQuickLink;
using ThaiX.Application.Features.QuickLinks.Commands.ReorderQuickLinks;
using ThaiX.Application.Features.QuickLinks.Commands.SaveQuickLink;
using ThaiX.Application.Features.QuickLinks.Queries.GetQuickLinks;
using ThaiX.Domain.Common.Constants;

namespace ThaiX.Presentation.Endpoints;

public static class QuickLinkEndpoints
{
    public static void MapQuickLinkEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/quick-links").WithTags("Quick Links");

        group.MapGet("/", async (ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetQuickLinksQuery(false), ct))).AllowAnonymous();

        group.MapGet("/admin", async (ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetQuickLinksQuery(true), ct)))
            .RequireAuthorization(Permissions.QuickLinkRead);

        group.MapPost("/", async ([FromBody] SaveQuickLinkRequest request, ISender sender, CancellationToken ct) =>
        {
            var id = await sender.Send(new SaveQuickLinkCommand(null, request.Title, request.Url, request.Description, request.IsActive), ct);
            return Results.Created($"/api/quick-links/{id}", new { id });
        }).RequireAuthorization(Permissions.QuickLinkWrite);

        group.MapPut("/{id:guid}", async (Guid id, [FromBody] SaveQuickLinkRequest request, ISender sender, CancellationToken ct) =>
        {
            try
            {
                var linkId = await sender.Send(new SaveQuickLinkCommand(id, request.Title, request.Url, request.Description, request.IsActive), ct);
                return Results.Ok(new { id = linkId });
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
        }).RequireAuthorization(Permissions.QuickLinkWrite);

        group.MapPut("/reorder", async ([FromBody] ReorderQuickLinksRequest request, ISender sender, CancellationToken ct) =>
        {
            try
            {
                await sender.Send(new ReorderQuickLinksCommand(request.OrderedIds), ct);
                return Results.NoContent();
            }
            catch (KeyNotFoundException)
            {
                return Results.Conflict();
            }
        }).RequireAuthorization(Permissions.QuickLinkWrite);

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteQuickLinkCommand(id), ct);
            return Results.NoContent();
        }).RequireAuthorization(Permissions.QuickLinkDelete);
    }

    public sealed record SaveQuickLinkRequest(string Title, string Url, string? Description, bool IsActive);
    public sealed record ReorderQuickLinksRequest(IReadOnlyList<Guid> OrderedIds);
}