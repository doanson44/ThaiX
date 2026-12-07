using FluentValidation;
using ThaiX.Application.Common.Constants;

namespace ThaiX.Application.Features.Games.Commands.SaveMilitaryTowerDefenseProgress;

public sealed class SaveMilitaryTowerDefenseProgressCommandValidator
    : AbstractValidator<SaveMilitaryTowerDefenseProgressCommand>
{
    public SaveMilitaryTowerDefenseProgressCommandValidator()
    {
        RuleFor(command => command.UserId)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.REQUIRED_FIELD);

        RuleFor(command => command.Progress)
            .NotNull()
            .WithErrorCode(ErrorCodes.REQUIRED_FIELD);

        When(command => command.Progress is not null, () =>
        {
            RuleFor(command => command.Progress.Credits)
                .InclusiveBetween(0, 1_000_000_000)
                .WithErrorCode(ErrorCodes.INVALID_RANGE);

            RuleFor(command => command.Progress.StartingFunds)
                .InclusiveBetween(0, 1_000_000)
                .WithErrorCode(ErrorCodes.INVALID_RANGE);

            RuleFor(command => command.Progress.TowerUnlocks)
                .NotNull()
                .Must(values => values is { Length: MilitaryTowerDefenseProgressDto.TowerSlotCount }
                    && values.All(value => value is 0 or 1))
                .WithErrorCode(ErrorCodes.INVALID_RANGE);

            RuleFor(command => command.Progress.LevelScores)
                .NotNull()
                .Must(values => values is { Length: MilitaryTowerDefenseProgressDto.LevelSlotCount }
                    && values.All(value => value is >= 0 and <= 1_000_000_000))
                .WithErrorCode(ErrorCodes.INVALID_RANGE);
        });
    }
}
