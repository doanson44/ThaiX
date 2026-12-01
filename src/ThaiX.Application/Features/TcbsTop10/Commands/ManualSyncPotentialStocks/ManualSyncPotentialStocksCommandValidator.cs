using FluentValidation;
using ThaiX.Application.Common.Constants;
using ThaiX.Application.Common.Interfaces;

namespace ThaiX.Application.Features.TcbsTop10.Commands.ManualSyncPotentialStocks;

public sealed class ManualSyncPotentialStocksCommandValidator
    : AbstractValidator<ManualSyncPotentialStocksCommand>
{
    public ManualSyncPotentialStocksCommandValidator(ITcbsPotentialStocksParser parser)
    {
        RuleFor(x => x.Html)
            .NotEmpty().WithErrorCode(ErrorCodes.REQUIRED_FIELD)
            .MaximumLength(5_000_000).WithErrorCode(ErrorCodes.INVALID_LENGTH);

        RuleFor(x => x.Html)
            .Must(html => parser.Parse(html).Count > 0)
            .WithErrorCode(ErrorCodes.INVALID_FORMAT)
            .When(x => !string.IsNullOrWhiteSpace(x.Html));
    }
}
