using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
using ThaiX.Application.Common.Helpers;
using ThaiX.Application.Common.Interfaces;
using ThaiX.Application.Features.Games.Queries.GetMilitaryTowerDefenseProgress;
using ThaiX.Domain.Aggregates.JsonBin;

namespace ThaiX.Application.Features.Games.Commands.SaveMilitaryTowerDefenseProgress;

public sealed class SaveMilitaryTowerDefenseProgressCommandHandler(IApplicationDbContext context)
    : IRequestHandler<SaveMilitaryTowerDefenseProgressCommand>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task Handle(
        SaveMilitaryTowerDefenseProgressCommand request,
        CancellationToken cancellationToken)
    {
        using var gate = await AsyncLock.GetLockByKey(
            $"games:military-tower-defense-progress:{request.UserId:N}").LockAsync(cancellationToken);

        var code = GetMilitaryTowerDefenseProgressQueryHandler.BuildCode(request.UserId);
        var bin = await context.JsonBins
            .FirstOrDefaultAsync(item => item.Code == code, cancellationToken);
        var content = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(request.Progress, JsonOptions));

        if (bin is null)
        {
            bin = JsonBin.Create(
                code,
                "Military Tower Defense player progress",
                JsonBinCategories.Config,
                content,
                tags: "games,military-tower-defense,progress",
                referenceId: request.UserId);
            context.JsonBins.Add(bin);
        }
        else
        {
            bin.ReplaceContent(content, "application/json", isCompressed: false);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
