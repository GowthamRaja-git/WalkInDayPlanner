using System.Diagnostics;
using Microsoft.Extensions.Logging;
using WalkIn.Application.Abstractions.Messaging;

namespace WalkIn.Application.Abstractions.Behaviors;

/// <summary>
/// Logs every request's name and duration. Written once, applied to every handler
/// by the mediator pipeline. Validation and caching behaviors will be added the same way.
/// </summary>
internal sealed partial class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            return await next();
        }
        finally
        {
            LogHandled(typeof(TRequest).Name, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }

    // Source-generated logging: no boxing or string formatting unless the level is enabled.
    [LoggerMessage(Level = LogLevel.Information, Message = "Handled {RequestName} in {ElapsedMs:0.0} ms")]
    private partial void LogHandled(string requestName, double elapsedMs);
}
