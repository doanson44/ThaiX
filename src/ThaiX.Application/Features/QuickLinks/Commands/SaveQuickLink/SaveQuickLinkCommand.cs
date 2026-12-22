using ThaiX.Application.Common.Interfaces.Messaging;

namespace ThaiX.Application.Features.QuickLinks.Commands.SaveQuickLink;

public sealed record SaveQuickLinkCommand(Guid? Id, string Title, string Url, string? Description, bool IsActive) : IAppCommand<Guid>;