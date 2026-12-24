using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using RateLimiting.DataAnnotations.Features;
using RateLimiting.DataAnnotations.Metadatas;
using Xunit;

namespace RateLimiting.DataAnnotations.Tests;

public class ApplicationBuilderExtensionsTests
{
    [Fact]
    public async Task InvokeAsync_ContinuesWithoutFeatureWhenEndpointHasNoUnitMetadata()
    {
        IRateLimiterUnitFeature? capturedFeature = null;
        var context = new DefaultHttpContext();
        var pipeline = BuildPipeline(nextContext =>
        {
            capturedFeature = nextContext.Features.Get<IRateLimiterUnitFeature>();
            return Task.CompletedTask;
        });

        await pipeline(context);

        Assert.Null(capturedFeature);
    }

    [Theory]
    [InlineData("42", UnitNullHandling.DisableRateLimiter)]
    [InlineData(null, UnitNullHandling.TreatAsEmptyUnit)]
    public async Task InvokeAsync_CreatesFeatureFromEndpointMetadata(
        string? metadataUnit,
        UnitNullHandling nullHandling)
    {
        IRateLimiterUnitFeature? capturedFeature = null;
        var metadata = new UnitMetadata(metadataUnit, nullHandling);
        var context = CreateContext(metadata);
        var pipeline = BuildPipeline(nextContext =>
        {
            capturedFeature = nextContext.Features.Get<IRateLimiterUnitFeature>();
            return Task.CompletedTask;
        });

        await pipeline(context);

        Assert.NotNull(capturedFeature);
        Assert.Equal(metadataUnit, capturedFeature.Unit);
        Assert.Equal(nullHandling, capturedFeature.UnitNullHandling);
        Assert.Equal(1, metadata.CallCount);
    }

    [Fact]
    public async Task InvokeAsync_PreservesExistingFeatureWithoutReadingMetadata()
    {
        var existingFeature = new UnitFeature("existing", UnitNullHandling.TreatAsEmptyUnit);
        IRateLimiterUnitFeature? capturedFeature = null;
        var metadata = new UnitMetadata("metadata", UnitNullHandling.DisableRateLimiter);
        var context = CreateContext(metadata);
        context.Features.Set<IRateLimiterUnitFeature>(existingFeature);
        var pipeline = BuildPipeline(nextContext =>
        {
            capturedFeature = nextContext.Features.Get<IRateLimiterUnitFeature>();
            return Task.CompletedTask;
        });

        await pipeline(context);

        Assert.Same(existingFeature, capturedFeature);
        Assert.Equal(0, metadata.CallCount);
    }

    private static DefaultHttpContext CreateContext(IRateLimiterUnitMetadata metadata)
    {
        var endpoint = new Endpoint(
            static _ => Task.CompletedTask,
            new EndpointMetadataCollection(metadata),
            "endpoint");
        var context = new DefaultHttpContext();
        context.SetEndpoint(endpoint);
        return context;
    }

    private static RequestDelegate BuildPipeline(RequestDelegate next)
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var applicationBuilder = new ApplicationBuilder(services);
        applicationBuilder.UseRateLimiterDataAnnotations();
        applicationBuilder.Run(next);
        return applicationBuilder.Build();
    }

    private sealed class UnitMetadata(string? unit, UnitNullHandling nullHandling)
        : IRateLimiterUnitMetadata
    {
        public int CallCount { get; private set; }

        public UnitNullHandling UnitNullHandling { get; } = nullHandling;

        public ValueTask<string?> GetUnitAsync(HttpContext context)
        {
            CallCount++;
            return ValueTask.FromResult(unit);
        }
    }

    private sealed class UnitFeature(string? unit, UnitNullHandling nullHandling)
        : IRateLimiterUnitFeature
    {
        public string? Unit { get; } = unit;

        public UnitNullHandling UnitNullHandling { get; } = nullHandling;
    }
}
