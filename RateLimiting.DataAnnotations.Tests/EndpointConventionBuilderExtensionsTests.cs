using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using RateLimiting.DataAnnotations.Metadatas;
using Xunit;

namespace RateLimiting.DataAnnotations.Tests;

public class EndpointConventionBuilderExtensionsTests
{
    [Fact]
    public void Apply_DoesNotAddPolicyWhenEndpointHasNoLimiterMetadata()
    {
        var endpointBuilder = CreateBuilder();
        var conventionBuilder = CreateConventionBuilder();

        conventionBuilder.Apply(endpointBuilder);

        Assert.Empty(endpointBuilder.Metadata.OfType<EnableRateLimitingAttribute>());
    }

    [Fact]
    public void Apply_AddsDataAnnotationsPolicyWhenEndpointHasOneLimiter()
    {
        var endpointBuilder = CreateBuilder(new RateLimiter.FixedWindowAttribute(1, 60));
        var conventionBuilder = CreateConventionBuilder();

        conventionBuilder.Apply(endpointBuilder);

        var enableRateLimiting = Assert.Single(
            endpointBuilder.Metadata.OfType<EnableRateLimitingAttribute>());
        Assert.Equal(nameof(IRateLimiterMetadata), enableRateLimiting.PolicyName);
    }

    [Fact]
    public void Apply_ReplacesExistingEnableRateLimitingMetadata()
    {
        var existing = new EnableRateLimitingAttribute("custom");
        var endpointBuilder = CreateBuilder(
            new RateLimiter.FixedWindowAttribute(1, 60),
            existing);
        var conventionBuilder = CreateConventionBuilder();

        conventionBuilder.Apply(endpointBuilder);

        Assert.DoesNotContain(existing, endpointBuilder.Metadata);
        var enableRateLimiting = Assert.Single(
            endpointBuilder.Metadata.OfType<EnableRateLimitingAttribute>());
        Assert.Equal(nameof(IRateLimiterMetadata), enableRateLimiting.PolicyName);
    }

    [Fact]
    public void Apply_ThrowsWhenEndpointHasMultipleLimiters()
    {
        var endpointBuilder = CreateBuilder(
            new RateLimiter.FixedWindowAttribute(1, 60),
            new RateLimiter.SlidingWindowAttribute(1, 60, 6));
        var conventionBuilder = CreateConventionBuilder();

        var exception = Assert.Throws<InvalidOperationException>(
            () => conventionBuilder.Apply(endpointBuilder));

        Assert.Equal("Only one rate limiter policy can be applied to an endpoint.", exception.Message);
    }

    private static TestEndpointConventionBuilder CreateConventionBuilder()
    {
        var builder = new TestEndpointConventionBuilder();
        builder.AddRateLimiterDataAnnotations();
        return builder;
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
