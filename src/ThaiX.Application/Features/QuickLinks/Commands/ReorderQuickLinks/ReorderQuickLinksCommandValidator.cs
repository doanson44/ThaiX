using FluentValidation;
using ThaiX.Application.Common.Constants;

namespace ThaiX.Application.Features.QuickLinks.Commands.ReorderQuickLinks;

public sealed class ReorderQuickLinksCommandValidator : AbstractValidator<ReorderQuickLinksCommand>
{
    public ReorderQuickLinksCommandValidator()
    {
        RuleFor(x => x.OrderedIds).NotEmpty().WithErrorCode(ErrorCodes.REQUIRED_FIELD)
            .Must(ids => ids is not null && ids.Distinct().Count() == ids.Count).WithErrorCode(ErrorCodes.INVALID_FORMAT);
    }
}