using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OpenIddict.EntityFrameworkCore;
using OpenIddict.EntityFrameworkCore.Models;

namespace ThaiX.Infrastructure.Persistence.OpenIddict;

public sealed class MariaDbOpenIddictApplicationStore(
    IOpenIddictEntityFrameworkCoreContext context,
    IOptionsMonitor<OpenIddictEntityFrameworkCoreOptions> options)
    : OpenIddictEntityFrameworkCoreApplicationStore(context, options)
{
    public override async IAsyncEnumerable<OpenIddictEntityFrameworkCoreApplication> FindByRedirectUriAsync(
        string uri,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(uri);

        var dbContext = await Context.GetDbContextAsync(cancellationToken);
        var applications = await dbContext.Set<OpenIddictEntityFrameworkCoreApplication>()
            .AsTracking()
            .ToListAsync(cancellationToken);

        foreach (var application in applications)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (application.RedirectUris?.Contains(uri, StringComparer.Ordinal) == true)
            {
                yield return application;
            }
        }
    }

    public override async IAsyncEnumerable<OpenIddictEntityFrameworkCoreApplication> FindByPostLogoutRedirectUriAsync(
        string uri,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(uri);

        var dbContext = await Context.GetDbContextAsync(cancellationToken);
        var applications = await dbContext.Set<OpenIddictEntityFrameworkCoreApplication>()
            .AsTracking()
            .ToListAsync(cancellationToken);

        foreach (var application in applications)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (application.PostLogoutRedirectUris?.Contains(uri, StringComparer.Ordinal) == true)
            {
                yield return application;
            }
        }
    }
}

public sealed class MariaDbOpenIddictScopeStore(
    IOpenIddictEntityFrameworkCoreContext context,
    IOptionsMonitor<OpenIddictEntityFrameworkCoreOptions> options)
    : OpenIddictEntityFrameworkCoreScopeStore(context, options)
{
    public override async IAsyncEnumerable<OpenIddictEntityFrameworkCoreScope> FindByResourceAsync(
        string resource,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(resource);

        var dbContext = await Context.GetDbContextAsync(cancellationToken);
        var scopes = await dbContext.Set<OpenIddictEntityFrameworkCoreScope>()
            .AsTracking()
            .ToListAsync(cancellationToken);

        foreach (var scope in scopes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (scope.Resources?.Contains(resource, StringComparer.Ordinal) == true)
            {
                yield return scope;
            }
        }
    }
}
