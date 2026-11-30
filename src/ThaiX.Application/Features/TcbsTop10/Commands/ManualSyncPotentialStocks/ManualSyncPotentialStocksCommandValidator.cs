using FluentValidation;
using ThaiX.Application.Common.Constants;

namespace ThaiX.Application.Features.TcbsTop10.Commands.ManualSyncPotentialStocks;

public sealed class ManualSyncPotentialStocksCommandValidator
    : AbstractValidator<ManualSyncPotentialStocksCommand>
{
    public ManualSyncPotentialStocksCommandValidator()
    {
        RuleFor(x => x.Html)
            .NotEmpty().WithErrorCode(ErrorCodes.REQUIRED_FIELD)
            .MaximumLength(5_000_000).WithErrorCode(ErrorCodes.INVALID_LENGTH);
    }
}
