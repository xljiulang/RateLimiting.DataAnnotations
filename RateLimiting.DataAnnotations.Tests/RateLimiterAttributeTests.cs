using Microsoft.AspNetCore.Http;
using System.Threading.RateLimiting;
using Xunit;

namespace RateLimiting.DataAnnotations.Tests;

public class RateLimiterAttributeTests
{
    [Fact]
    public void FixedWindow_MapsOptionsAndPartitionKey()
    {
        var key = CreateKey();
        var attribute = new FixedWindowProbe(7, 12)
        {
            AutoReplenishment = false,
            QueueLimit = 3,
            QueueProcessingOrder = QueueProcessingOrder.NewestFirst
        };

        var partition = attribute.GetPartition(key);
        var options = attribute.CreateOptions(key);

        Assert.Equal(key, partition.PartitionKey);
        Assert.NotNull(partition.Factory);
        Assert.Equal(7, options.PermitLimit);
        Assert.Equal(TimeSpan.FromSeconds(12), options.Window);
        Assert.False(options.AutoReplenishment);
        Assert.Equal(3, options.QueueLimit);
        Assert.Equal(QueueProcessingOrder.NewestFirst, options.QueueProcessingOrder);
    }

    [Fact]
    public void SlidingWindow_MapsOptionsAndPartitionKey()
    {
        var key = CreateKey();
        var attribute = new SlidingWindowProbe(9, 30, 6)
        {
            AutoReplenishment = false,
            QueueLimit = 4,
            QueueProcessingOrder = QueueProcessingOrder.NewestFirst
        };

        var partition = attribute.GetPartition(key);
        var options = attribute.CreateOptions(key);

        Assert.Equal(key, partition.PartitionKey);
        Assert.NotNull(partition.Factory);
        Assert.Equal(9, options.PermitLimit);
        Assert.Equal(TimeSpan.FromSeconds(30), options.Window);
        Assert.Equal(6, options.SegmentsPerWindow);
        Assert.False(options.AutoReplenishment);
        Assert.Equal(4, options.QueueLimit);
        Assert.Equal(QueueProcessingOrder.NewestFirst, options.QueueProcessingOrder);
    }

    [Fact]
    public void TokenBucket_MapsOptionsAndPartitionKey()
    {
        var key = CreateKey();
        var attribute = new TokenBucketProbe
        {
            TokenLimit = 10,
            TokensPerPeriod = 3,
            ReplenishmentPeriodSeconds = 15,
            AutoReplenishment = false,
            QueueLimit = 5,
            QueueProcessingOrder = QueueProcessingOrder.NewestFirst
        };

        var partition = attribute.GetPartition(key);
        var options = attribute.CreateOptions(key);

        Assert.Equal(key, partition.PartitionKey);
        Assert.NotNull(partition.Factory);
        Assert.Equal(10, options.TokenLimit);
        Assert.Equal(3, options.TokensPerPeriod);
        Assert.Equal(TimeSpan.FromSeconds(15), options.ReplenishmentPeriod);
        Assert.False(options.AutoReplenishment);
        Assert.Equal(5, options.QueueLimit);
        Assert.Equal(QueueProcessingOrder.NewestFirst, options.QueueProcessingOrder);
    }

    [Fact]
    public void Concurrency_MapsOptionsAndPartitionKey()
    {
        var key = CreateKey();
        var attribute = new ConcurrencyProbe(8)
        {
            QueueLimit = 2,
            QueueProcessingOrder = QueueProcessingOrder.NewestFirst
        };

        var partition = attribute.GetPartition(key);
        var options = attribute.CreateOptions(key);

        Assert.Equal(key, partition.PartitionKey);
        Assert.NotNull(partition.Factory);
        Assert.Equal(8, options.PermitLimit);
        Assert.Equal(2, options.QueueLimit);
        Assert.Equal(QueueProcessingOrder.NewestFirst, options.QueueProcessingOrder);
    }

    private static UnitPartitionKey CreateKey()
    {
        var endpoint = new Endpoint(
            static _ => Task.CompletedTask,
            new EndpointMetadataCollection(),
            "endpoint");
        return new UnitPartitionKey(endpoint, "unit");
    }

    private sealed class FixedWindowProbe(int permitLimit, int windowSeconds)
        : RateLimiter.FixedWindowAttribute(permitLimit, windowSeconds)
    {
        public FixedWindowRateLimiterOptions CreateOptions(UnitPartitionKey key)
        {
            return base.GetLimiterOptions(key);
        }
    }

    private sealed class SlidingWindowProbe(
        int permitLimit,
        int windowSeconds,
        int segmentsPerWindow)
        : RateLimiter.SlidingWindowAttribute(permitLimit, windowSeconds, segmentsPerWindow)
    {
        public SlidingWindowRateLimiterOptions CreateOptions(UnitPartitionKey key)
        {
            return base.GetLimiterOptions(key);
        }
    }

    private sealed class TokenBucketProbe : RateLimiter.TokenBucketAttribute
    {
        public TokenBucketRateLimiterOptions CreateOptions(UnitPartitionKey key)
        {
            return base.GetLimiterOptions(key);
        }
    }

    private sealed class ConcurrencyProbe(int permitLimit)
        : RateLimiter.ConcurrencyAttribute(permitLimit)
    {
        public ConcurrencyLimiterOptions CreateOptions(UnitPartitionKey key)
        {
            return base.GetLimiterOptions(key);
        }
    }
}
