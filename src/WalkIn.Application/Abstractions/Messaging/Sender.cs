using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace WalkIn.Application.Abstractions.Messaging;

/// <summary>
/// A small hand-written mediator (MediatR has needed a commercial license since v13).
///
/// <see cref="ISender.Send{TResponse}"/> only knows the response type at compile time,
/// not the concrete request type. So for each request type we build, once, a typed
/// <see cref="RequestDispatcher{TRequest,TResponse}"/> by reflection and cache it.
/// After that every call is a dictionary lookup and normal generic code.
/// </summary>
internal sealed class Sender(IServiceProvider serviceProvider) : ISender
{
    private static readonly ConcurrentDictionary<Type, object> Dispatchers = new();

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var dispatcher = (IRequestDispatcher<TResponse>)Dispatchers.GetOrAdd(
            request.GetType(),
            static requestType => Activator.CreateInstance(
                typeof(RequestDispatcher<,>).MakeGenericType(requestType, typeof(TResponse)))!);

        return dispatcher.Dispatch(request, serviceProvider, cancellationToken);
    }

    private interface IRequestDispatcher<TResponse>
    {
        Task<TResponse> Dispatch(IRequest<TResponse> request, IServiceProvider services, CancellationToken cancellationToken);
    }

    private sealed class RequestDispatcher<TRequest, TResponse> : IRequestDispatcher<TResponse>
        where TRequest : IRequest<TResponse>
    {
        public Task<TResponse> Dispatch(IRequest<TResponse> request, IServiceProvider services, CancellationToken cancellationToken)
        {
            var typedRequest = (TRequest)request;
            var handler = services.GetRequiredService<IRequestHandler<TRequest, TResponse>>();

            RequestHandlerDelegate<TResponse> pipeline = () => handler.Handle(typedRequest, cancellationToken);

            // Wrap the handler in each behavior. Reverse order so the first registered behavior runs outermost.
            foreach (var behavior in services.GetServices<IPipelineBehavior<TRequest, TResponse>>().Reverse())
            {
                var next = pipeline;
                pipeline = () => behavior.Handle(typedRequest, next, cancellationToken);
            }

            return pipeline();
        }
    }
}
