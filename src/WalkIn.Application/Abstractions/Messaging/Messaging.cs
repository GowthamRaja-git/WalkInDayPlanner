namespace WalkIn.Application.Abstractions.Messaging;

// CQRS (Command Query Responsibility Segregation): reads and writes are separate
// request types with separate handlers. A query only reads and returns data; a
// command changes state. They can then evolve on their own, e.g. queries later
// read from a cache or Azure AI Search while commands keep writing to SQL.

/// <summary>Any request the mediator can dispatch; <typeparamref name="TResponse"/> is what it returns.</summary>
public interface IRequest<TResponse>;

/// <summary>A read-only request. Handlers must not change state.</summary>
public interface IQuery<TResponse> : IRequest<TResponse>;

/// <summary>A request that changes state (first one arrives in Phase 2: save an extracted drive).</summary>
public interface ICommand<TResponse> : IRequest<TResponse>;

/// <summary>Handles exactly one request type. One use case = one handler class.</summary>
public interface IRequestHandler<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}

/// <summary>Delegate for "run the rest of the pipeline" passed to each behavior.</summary>
public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();

/// <summary>
/// Pipeline behavior (Decorator pattern): code that wraps every handler, such as
/// logging, validation or caching. Each behavior does its work and calls
/// <c>next()</c>, so handlers stay focused on the use case itself.
/// </summary>
public interface IPipelineBehavior<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken);
}

/// <summary>
/// Mediator pattern: endpoints send a request object and don't need to know which
/// class handles it. This keeps endpoints thin and gives one place to add
/// pipeline behaviors.
/// </summary>
public interface ISender
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}
