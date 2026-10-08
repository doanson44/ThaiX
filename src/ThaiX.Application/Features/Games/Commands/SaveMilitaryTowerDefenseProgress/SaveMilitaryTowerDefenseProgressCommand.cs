using MediatR;
using ThaiX.Application.Features.Games;

namespace ThaiX.Application.Features.Games.Commands.SaveMilitaryTowerDefenseProgress;

public sealed record SaveMilitaryTowerDefenseProgressCommand(
    Guid UserId,
    MilitaryTowerDefenseProgressDto Progress) : IRequest;
