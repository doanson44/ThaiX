using MediatR;
using ThaiX.Application.Common.Interfaces.Messaging;

namespace ThaiX.Application.Features.QuickLinks.Commands.ReorderQuickLinks;

public sealed record ReorderQuickLinksCommand(IReadOnlyList<Guid> OrderedIds) : IAppCommand<Unit>;