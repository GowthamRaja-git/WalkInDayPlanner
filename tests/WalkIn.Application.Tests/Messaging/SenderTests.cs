using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using WalkIn.Application.Abstractions.Messaging;
using WalkIn.Application.Abstractions.Persistence;
using WalkIn.Application.Tests.Fakes;
using WalkIn.Application.WalkIns.GetWalkInsForDay;
using WalkIn.Tests.Builders;

namespace WalkIn.Application.Tests.Messaging;

public class SenderTests
{
    private sealed record Ping(string Message) : IQuery<string>;

    private sealed class PingHandler(List<string> calls) : IRequestHandler<Ping, string>
    {
        public Task<string> Handle(Ping request, CancellationToken cancellationToken)
        {
            calls.Add("handler");
            return Task.FromResult($"pong: {request.Message}");
        }
    }

    private sealed class RecordingBehavior(List<string> calls, string name) : IPipelineBehavior<Ping, string>
    {
        public async Task<string> Handle(Ping request, RequestHandlerDelegate<string> next, CancellationToken cancellationToken)
        {
            calls.Add($"{name} before");
            var response = await next();
            calls.Add($"{name} after");
            return response;
        }
    }

    [Fact]
    public async Task Runs_behaviors_around_the_handler_in_registration_order()
    {
        var calls = new List<string>();
        var services = new ServiceCollection()
            .AddSingleton(calls)
            .AddScoped<ISender, Sender>()
            .AddScoped<IRequestHandler<Ping, string>, PingHandler>()
            .AddScoped<IPipelineBehavior<Ping, string>>(_ => new RecordingBehavior(calls, "outer"))
            .AddScoped<IPipelineBehavior<Ping, string>>(_ => new RecordingBehavior(calls, "inner"))
            .BuildServiceProvider();

        var response = await services.GetRequiredService<ISender>().Send(new Ping("hi"), TestContext.Current.CancellationToken);

        response.ShouldBe("pong: hi");
        calls.ShouldBe(["outer before", "inner before", "handler", "inner after", "outer after"]);
    }

    [Fact]
    public async Task AddApplication_wires_the_GetWalkInsForDay_handler_and_options()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["SearchDefaults:Keywords:0"] = "Blazor" })
            .Build();
        var drive = new WalkInDriveBuilder().WithSkills("Blazor").On(new DateOnly(2026, 12, 5)).Build();

        var services = new ServiceCollection()
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 5, 6, 0, 0, TimeSpan.Zero)))
            .AddSingleton<IWalkInDriveRepository>(new InMemoryWalkInDriveRepository(drive))
            .AddApplication(configuration)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        await using var scope = services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(new GetWalkInsForDayQuery(), TestContext.Current.CancellationToken);

        result.Date.ShouldBe(new DateOnly(2026, 12, 5));
        result.Keywords.ShouldBe(["Blazor"]);
        result.Items.ShouldHaveSingleItem();
    }
}
