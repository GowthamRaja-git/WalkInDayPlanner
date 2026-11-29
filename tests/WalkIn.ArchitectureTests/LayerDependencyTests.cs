using System.Reflection;
using NetArchTest.Rules;
using WalkIn.Application.Abstractions.Messaging;
using WalkIn.Domain.WalkIns;

namespace WalkIn.ArchitectureTests;

/// <summary>
/// Architecture tests turn the Clean Architecture rule ("dependencies point
/// inward") from a convention into a failing build. If someone adds
/// `using Microsoft.EntityFrameworkCore;` to a domain class, CI goes red.
/// </summary>
public class LayerDependencyTests
{
    private static readonly Assembly Domain = typeof(WalkInDrive).Assembly;
    private static readonly Assembly Application = typeof(WalkIn.Application.DependencyInjection).Assembly;
    private static readonly Assembly Infrastructure = typeof(WalkIn.Infrastructure.DependencyInjection).Assembly;

    private const string ApplicationNs = "WalkIn.Application";
    private const string InfrastructureNs = "WalkIn.Infrastructure";
    private const string ApiNs = "WalkIn.Api";

    [Fact]
    public void Domain_does_not_depend_on_other_layers_or_frameworks() =>
        Types.InAssembly(Domain)
            .ShouldNot()
            .HaveDependencyOnAny(
                ApplicationNs,
                InfrastructureNs,
                ApiNs,
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                "Microsoft.Extensions",
                "Azure",
                "System.Data")
            .GetResult()
            .ShouldPass();

    [Fact]
    public void Domain_references_only_the_base_class_library()
    {
        var references = Domain.GetReferencedAssemblies().Select(a => a.Name!).ToList();

        references.Where(name => !name.StartsWith("System", StringComparison.Ordinal))
            .ShouldBeEmpty($"Domain may reference only the BCL, but references: {string.Join(", ", references)}");
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_api_or_data_access() =>
        Types.InAssembly(Application)
            .ShouldNot()
            .HaveDependencyOnAny(InfrastructureNs, ApiNs, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Azure")
            .GetResult()
            .ShouldPass();

    [Fact]
    public void Infrastructure_does_not_depend_on_the_api() =>
        Types.InAssembly(Infrastructure)
            .ShouldNot()
            .HaveDependencyOn(ApiNs)
            .GetResult()
            .ShouldPass();

    [Fact]
    public void Request_handlers_are_internal_and_sealed_so_they_are_only_reached_through_the_mediator()
    {
        var handlers = Application.GetTypes()
            .Where(t => t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)))
            .ToList();

        handlers.ShouldNotBeEmpty();
        handlers.Where(t => t.IsPublic || !t.IsSealed).Select(t => t.FullName).ShouldBeEmpty();
    }
}

internal static class ArchitectureResultExtensions
{
    public static void ShouldPass(this NetArchTest.Rules.TestResult result) =>
        result.IsSuccessful.ShouldBeTrue(
            "Types breaking the rule: " + string.Join(", ", result.FailingTypeNames ?? []));
}
