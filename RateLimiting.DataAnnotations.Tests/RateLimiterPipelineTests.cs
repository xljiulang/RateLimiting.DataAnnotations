using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using RateLimiting.DataAnnotations.Features;
using RateLimiting.DataAnnotations.Metadatas;
using System.Threading.RateLimiting;
using Xunit;

namespace RateLimiting.DataAnnotations.Tests;

public class RateLimiterPipelineTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public async Task Pipeline_PassesRequestWithoutEndpointOrLimiterMetadata(
        bool includeEndpoint,
        bool includeLimiterMetadata)
    {
        using var harness = new PipelineHarness();
        var context = harness.CreateContext(
            includeEndpoint: includeEndpoint,
            includeLimiterMetadata: includeLimiterMetadata);

        await harness.Pipeline(context);

        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(0, harness.LimiterMetadata.CallCount);
        Assert.Equal(0, harness.RejectedCount);
    }

    [Fact]
    public async Task Pipeline_DisablesLimiterForNullUnitByDefault()
    {
        using var harness = new PipelineHarness();

        foreach (var _ in Enumerable.Range(0, 3))
        {
            var context = harness.CreateContext(unit: null);

            await harness.Pipeline(context);

            Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        }

        Assert.Equal(0, harness.LimiterMetadata.CallCount);
        Assert.Equal(0, harness.RejectedCount);
    }

    [Fact]
    public async Task Pipeline_TreatsNullUnitAsEmptyUnitAndInvokesRejectedHandler()
    {
        using var harness = new PipelineHarness();
        var firstContext = harness.CreateContext(
            unit: null,
            nullHandling: UnitNullHandling.TreatAsEmptyUnit);
        var secondContext = harness.CreateContext(
            unit: null,
            nullHandling: UnitNullHandling.TreatAsEmptyUnit);

        await harness.Pipeline(firstContext);
        await harness.Pipeline(secondContext);

        Assert.Equal(StatusCodes.Status200OK, firstContext.Response.StatusCode);
        Assert.Equal(StatusCodes.Status429TooManyRequests, secondContext.Response.StatusCode);
        Assert.True(harness.LimiterMetadata.CallCount > 0);
        Assert.Equal(string.Empty, harness.LimiterMetadata.LastKey?.Unit);
        Assert.Equal(1, harness.RejectedCount);
    }

    [Fact]
    public async Task Pipeline_UsesIndependentBucketsForDifferentUnits()
    {
        using var harness = new PipelineHarness();
        var firstAContext = harness.CreateContext(unit: "a");
        var firstBContext = harness.CreateContext(unit: "b");
        var secondAContext = harness.CreateContext(unit: "a");

        await harness.Pipeline(firstAContext);
        await harness.Pipeline(firstBContext);
        await harness.Pipeline(secondAContext);

        Assert.Equal(StatusCodes.Status200OK, firstAContext.Response.StatusCode);
        Assert.Equal(StatusCodes.Status200OK, firstBContext.Response.StatusCode);
        Assert.Equal(
            StatusCodes.Status429TooManyRequests,
            secondAContext.Response.StatusCode);
        Assert.True(harness.LimiterMetadata.CallCount > 0);
        Assert.Equal(1, harness.RejectedCount);
    }

    [Fact]
    public async Task Pipeline_UsesEmptyUnitWhenUnitFeatureIsMissing()
    {
        using var harness = new PipelineHarness();
        var firstContext = harness.CreateContext(includeFeature: false);
        var secondContext = harness.CreateContext(includeFeature: false);

        await harness.Pipeline(firstContext);
        await harness.Pipeline(secondContext);

        Assert.Equal(StatusCodes.Status200OK, firstContext.Response.StatusCode);
        Assert.Equal(
            StatusCodes.Status429TooManyRequests,
            secondContext.Response.StatusCode);
        Assert.True(harness.LimiterMetadata.CallCount > 0);
        Assert.Equal(string.Empty, harness.LimiterMetadata.LastKey?.Unit);
        Assert.Equal(1, harness.RejectedCount);
    }

    [Fact]
    public async Task Pipeline_ThrowsForUnsupportedNullHandlingValue()
    {
        using var harness = new PipelineHarness();
        var context = harness.CreateContext(
            unit: null,
            nullHandling: (UnitNullHandling)42);

        var exception = await Assert.ThrowsAsync<NotSupportedException>(
            () => harness.Pipeline(context));

        Assert.Equal("UnitNullHandling value is not supported.", exception.Message);
        Assert.Equal(0, harness.LimiterMetadata.CallCount);
    }

    private sealed class PipelineHarness : IDisposable
    {
        private readonly Endpoint _limitedEndpoint;

        public PipelineHarness()
        {
            LimiterMetadata = new RecordingLimiterMetadata(CreateSinglePermitPartition);
            _limitedEndpoint = new Endpoint(
                static _ => Task.CompletedTask,
                new EndpointMetadataCollection(
                    LimiterMetadata,
                    new EnableRateLimitingAttribute(nameof(IRateLimiterMetadata))),
                "limited endpoint");

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddRateLimiterDataAnnotations((context, _) =>
            {
                RejectedCount++;
                context.HttpContext.Response.StatusCode =
                    StatusCodes.Status429TooManyRequests;
                return ValueTask.CompletedTask;
            });
            Services = services.BuildServiceProvider();

            var applicationBuilder = new ApplicationBuilder(Services);
            applicationBuilder.UseRateLimiter();
            applicationBuilder.Run(static _ => Task.CompletedTask);
            Pipeline = applicationBuilder.Build();
        }

        public ServiceProvider Services { get; }

        public RequestDelegate Pipeline { get; }

        public RecordingLimiterMetadata LimiterMetadata { get; }

        public int RejectedCount { get; private set; }

        public DefaultHttpContext CreateContext(
            string? unit = "unit",
            UnitNullHandling nullHandling = UnitNullHandling.DisableRateLimiter,
            bool includeEndpoint = true,
            bool includeLimiterMetadata = true,
            bool includeFeature = true)
        {
            var context = new DefaultHttpContext
            {
                RequestServices = Services
            };

            if (includeEndpoint)
            {
                var endpoint = includeLimiterMetadata
                    ? _limitedEndpoint
                    : new Endpoint(
                        static _ => Task.CompletedTask,
                        new EndpointMetadataCollection(),
                        "unlimited endpoint");
                context.SetEndpoint(endpoint);
            }

            if (includeFeature)
            {
                context.Features.Set<IRateLimiterUnitFeature>(
                    new UnitFeature(unit, nullHandling));
            }

            return context;
        }

        public void Dispose()
        {
            Services.Dispose();
        }

        private static RateLimitPartition<UnitPartitionKey> CreateSinglePermitPartition(
            UnitPartitionKey key)
        {
            return RateLimitPartition.GetFixedWindowLimiter(
                key,
                static _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 1,
                    Window = TimeSpan.FromMinutes(1),
                    AutoReplenishment = false,
                    QueueLimit = 0
                });
        }
    }

    private sealed class RecordingLimiterMetadata(
        Func<UnitPartitionKey, RateLimitPartition<UnitPartitionKey>> createPartition)
        : IRateLimiterMetadata
    {
        public int CallCount { get; private set; }

        public UnitPartitionKey? LastKey { get; private set; }

        public RateLimitPartition<UnitPartitionKey> GetPartition(UnitPartitionKey key)
        {
            CallCount++;
            LastKey = key;
            return createPartition(key);
        }
    }

    private sealed class UnitFeature(string? unit, UnitNullHandling nullHandling)
        : IRateLimiterUnitFeature
    {
        public string? Unit { get; } = unit;

        public UnitNullHandling UnitNullHandling { get; } = nullHandling;
    }
}
