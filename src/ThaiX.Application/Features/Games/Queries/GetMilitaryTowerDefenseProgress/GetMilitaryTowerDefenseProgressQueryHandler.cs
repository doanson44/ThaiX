using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
using ThaiX.Application.Common.Interfaces;
using ThaiX.Application.Features.Games;

namespace ThaiX.Application.Features.Games.Queries.GetMilitaryTowerDefenseProgress;

public sealed class GetMilitaryTowerDefenseProgressQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetMilitaryTowerDefenseProgressQuery, MilitaryTowerDefenseProgressDto?>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<MilitaryTowerDefenseProgressDto?> Handle(
        GetMilitaryTowerDefenseProgressQuery request,
        CancellationToken cancellationToken)
    {
        var code = BuildCode(request.UserId);
        var content = await context.JsonBins
            .AsNoTracking()
            .Where(item => item.Code == code)
            .Select(item => item.Content)
            .FirstOrDefaultAsync(cancellationToken);

        if (content is null || content.Length == 0)
            return null;

        return JsonSerializer.Deserialize<MilitaryTowerDefenseProgressDto>(
            Encoding.UTF8.GetString(content), JsonOptions)
            ?? throw new InvalidOperationException("Stored Military Tower Defense progress is invalid.");
    }

    internal static string BuildCode(Guid userId) =>
        $"GAMES_MILITARY_TOWER_DEFENSE_PROGRESS_{userId:N}".ToUpperInvariant();
}
