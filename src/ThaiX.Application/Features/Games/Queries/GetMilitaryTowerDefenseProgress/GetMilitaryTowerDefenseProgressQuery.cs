using MediatR;
using ThaiX.Application.Features.Games;

namespace ThaiX.Application.Features.Games.Queries.GetMilitaryTowerDefenseProgress;

public sealed record GetMilitaryTowerDefenseProgressQuery(Guid UserId)
    : IRequest<MilitaryTowerDefenseProgressDto?>;
