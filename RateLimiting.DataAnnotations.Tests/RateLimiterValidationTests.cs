using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using System.Threading.RateLimiting;
using Xunit;

namespace RateLimiting.DataAnnotations.Tests;

public class RateLimiterValidationTests
{
    [Theory]
    [InlineData(0, 60)]
    [InlineData(1, 0)]
    public void FixedWindow_RejectsInvalidConstructorArguments(
        int permitLimit,
        int windowSeconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RateLimiter.FixedWindowAttribute(permitLimit, windowSeconds));
    }

    [Theory]
    [InlineData(0, 60, 6)]
    [InlineData(1, 0, 6)]
    [InlineData(1, 60, 0)]
    public void SlidingWindow_RejectsInvalidConstructorArguments(
        int permitLimit,
        int windowSeconds,
        int segmentsPerWindow)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RateLimiter.SlidingWindowAttribute(
                permitLimit,
                windowSeconds,
                segmentsPerWindow));
    }

    [Fact]
    public void Concurrency_RejectsInvalidConstructorArgument()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RateLimiter.ConcurrencyAttribute(0));
    }

    [Fact]
    public void EndpointConvention_RejectsUnconfiguredTokenBucketAtStartup()
    {
        var endpointBuilder = CreateBuilder(new RateLimiter.TokenBucketAttribute());

        Assert.Throws<ArgumentOutOfRangeException>(() => ApplyConvention(endpointBuilder));
    }

    [Fact]
    public void EndpointConvention_RejectsNegativeQueueLimitAtStartup()
    {
        var endpointBuilder = CreateBuilder(
            new RateLimiter.ConcurrencyAttribute(1)
            {
                QueueLimit = -1
            });

        Assert.Throws<ArgumentOutOfRangeException>(() => ApplyConvention(endpointBuilder));
    }

    [Fact]
    public void EndpointConvention_RejectsInvalidQueueProcessingOrderAtStartup()
    {
        var endpointBuilder = CreateBuilder(
            new RateLimiter.ConcurrencyAttribute(1)
            {
                QueueProcessingOrder = (QueueProcessingOrder)42
            });

        Assert.Throws<ArgumentOutOfRangeException>(() => ApplyConvention(endpointBuilder));
    }

    [Fact]
    public void EndpointConvention_AcceptsValidConfiguration()
    {
        var endpointBuilder = CreateBuilder(
            new RateLimiter.TokenBucketAttribute
            {
                TokenLimit = 10,
                TokensPerPeriod = 2,
                ReplenishmentPeriodSeconds = 30,
                QueueLimit = 1,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst
            });

        ApplyConvention(endpointBuilder);

        Assert.Single(endpointBuilder.Metadata.OfType<EnableRateLimitingAttribute>());
    }

    [Fact]
    public void GetPartition_FactoryRevalidatesMutableConfiguration()
    {
        var attribute = new RateLimiter.ConcurrencyAttribute(1)
        {
            QueueLimit = -1
        };
        var key = new UnitPartitionKey(
            new Endpoint(
                static _ => Task.CompletedTask,
                new EndpointMetadataCollection(),
                "endpoint"),
            "unit");
        var partition = attribute.GetPartition(key);

        Assert.Throws<ArgumentOutOfRangeException>(() => partition.Factory(key));
    }

    private static void ApplyConvention(RouteEndpointBuilder endpointBuilder)
    {
        var builder = new TestEndpointConventionBuilder();
        builder.AddRateLimiterDataAnnotations();
        builder.Apply(endpointBuilder);
    }

    private static RouteEndpointBuilder CreateBuilder(params object[] metadata)
    {
        var builder = new RouteEndpointBuilder(
            static _ => Task.CompletedTask,
            RoutePatternFactory.Parse("/"),
            order: 0);
        foreach (var item in metadata)
        {
            builder.Metadata.Add(item);
        }

        return builder;
    }

    private sealed class TestEndpointConventionBuilder : IEndpointConventionBuilder
    {
        private readonly List<Action<EndpointBuilder>> _conventions = [];

        public void Add(Action<EndpointBuilder> convention)
        {
            _conventions.Add(convention);
        }

        public void Apply(EndpointBuilder endpointBuilder)
        {
            foreach (var convention in _conventions)
            {
                convention(endpointBuilder);
            }
        }
    }
}
