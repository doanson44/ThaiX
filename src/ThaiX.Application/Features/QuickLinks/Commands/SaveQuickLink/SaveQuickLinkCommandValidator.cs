using FluentValidation;
using ThaiX.Application.Common.Constants;

namespace ThaiX.Application.Features.QuickLinks.Commands.SaveQuickLink;

public sealed class SaveQuickLinkCommandValidator : AbstractValidator<SaveQuickLinkCommand>
{
    public SaveQuickLinkCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithErrorCode(ErrorCodes.REQUIRED_FIELD)
            .MaximumLength(150).WithErrorCode(ErrorCodes.INVALID_LENGTH);
        RuleFor(x => x.Url).NotEmpty().WithErrorCode(ErrorCodes.REQUIRED_FIELD)
            .MaximumLength(2048).WithErrorCode(ErrorCodes.INVALID_LENGTH)
            .Must(BeHttpUrl).WithErrorCode(ErrorCodes.INVALID_FORMAT);
        RuleFor(x => x.Description).MaximumLength(500).WithErrorCode(ErrorCodes.INVALID_LENGTH);
    }

    private static bool BeHttpUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}