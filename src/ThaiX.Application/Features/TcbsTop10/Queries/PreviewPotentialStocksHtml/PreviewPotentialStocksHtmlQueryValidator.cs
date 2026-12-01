using FluentValidation;
using ThaiX.Application.Common.Constants;
using ThaiX.Application.Common.Interfaces;

namespace ThaiX.Application.Features.TcbsTop10.Queries.PreviewPotentialStocksHtml;

public sealed class PreviewPotentialStocksHtmlQueryValidator
    : AbstractValidator<PreviewPotentialStocksHtmlQuery>
{
    public PreviewPotentialStocksHtmlQueryValidator(ITcbsPotentialStocksParser parser)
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
