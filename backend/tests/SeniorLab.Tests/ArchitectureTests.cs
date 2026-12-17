using FluentAssertions;
using SeniorLab.Application.Abstractions;
using SeniorLab.Domain.Orders;
using SeniorLab.Infrastructure.Parallelism;

namespace SeniorLab.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void Domain_Should_Not_Depend_On_Outer_Layers()
    {
        var domainAssembly = typeof(Order).Assembly;
        var referencedNames = domainAssembly.GetReferencedAssemblies().Select(a => a.Name).ToList();

        referencedNames.Should().NotContain("SeniorLab.Application");
        referencedNames.Should().NotContain("SeniorLab.Infrastructure");
        referencedNames.Should().NotContain("SeniorLab.Api");
    }

    [Fact]
    public void Application_Should_Not_Depend_On_Infrastructure_Or_Api()
    {
        var appAssembly = typeof(IBatchProcessor).Assembly;
        var referencedNames = appAssembly.GetReferencedAssemblies().Select(a => a.Name).ToList();

        referencedNames.Should().Contain("SeniorLab.Domain");
        referencedNames.Should().NotContain("SeniorLab.Infrastructure");
        referencedNames.Should().NotContain("SeniorLab.Api");
    }

    [Fact]
    public void All_BatchProcessors_Should_Be_Sealed_For_Performance_And_Safety()
    {
        var infraAssembly = typeof(ChannelBatchProcessor).Assembly;
        var processorTypes = infraAssembly.GetTypes()
            .Where(t => typeof(IBatchProcessor).IsAssignableFrom(t) && t is { IsClass: true, IsAbstract: false })
            .ToList();

        processorTypes.Should().HaveCount(3);
        processorTypes.Should().OnlyContain(t => t.IsSealed);
    }
}
