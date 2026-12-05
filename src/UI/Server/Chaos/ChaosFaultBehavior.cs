using MediatR;

namespace ClearMeasure.Bootcamp.UI.Server.Chaos;

/// <summary>
/// MediatR pipeline behavior that throws <see cref="ChaosInjectedException"/> when the per-request
/// <see cref="ChaosFaultState"/> has a <c>db</c> fault armed. This is the least invasive seam for simulating a
/// database failure: it fires before any EF Core query runs, without touching <c>DataContext</c> or connection
/// strings.
/// </summary>
/// <typeparam name="TRequest">The MediatR request type.</typeparam>
/// <typeparam name="TResponse">The MediatR response type.</typeparam>
/// <param name="httpContextAccessor">Gives access to the current <see cref="HttpContext"/> so the behavior
/// can read the fault armed by <see cref="ChaosFaultInjectionMiddleware"/> via <c>HttpContext.Items</c>,
/// which is always the same instance for the request regardless of DI scope.
/// </param>
public sealed class ChaosFaultBehavior<TRequest, TResponse>(IHttpContextAccessor httpContextAccessor)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const string ItemsKey = "ChaosFault";

    /// <inheritdoc />
    public Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> continuation,
        CancellationToken cancellationToken) =>
        httpContextAccessor.HttpContext?.Items[ItemsKey] as string == "db"
            ? throw new ChaosInjectedException("db")
            : continuation();
}
