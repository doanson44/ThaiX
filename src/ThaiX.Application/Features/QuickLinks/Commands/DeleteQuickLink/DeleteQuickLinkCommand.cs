using ThaiX.Application.Common.Interfaces.Messaging;

namespace ThaiX.Application.Features.QuickLinks.Commands.DeleteQuickLink;

public sealed record DeleteQuickLinkCommand(Guid Id) : IAppCommand<Guid>;