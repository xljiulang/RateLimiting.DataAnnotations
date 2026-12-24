using Microsoft.AspNetCore.Http;
using Xunit;

namespace RateLimiting.DataAnnotations.Tests;

public class UnitPartitionKeyTests
{
    [Fact]
    public void SameEndpointAndUnit_AreEqualAndHaveSameHashCode()
    {
        var endpoint = CreateEndpoint("endpoint");
        var left = new UnitPartitionKey(endpoint, "unit");
        var right = new UnitPartitionKey(endpoint, "unit");

        Assert.True(left.Equals(right));
        Assert.True(left.Equals((object)right));
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
        Assert.True(left == right);
        Assert.False(left != right);
    }

    [Fact]
    public void DifferentEndpointOrUnit_AreNotEqual()
    {
        var endpoint = CreateEndpoint("endpoint");
        var sameEndpoint = new UnitPartitionKey(endpoint, "first");
        var differentUnit = new UnitPartitionKey(endpoint, "second");
        var differentEndpoint = new UnitPartitionKey(CreateEndpoint("other"), "first");

        Assert.False(sameEndpoint.Equals(differentUnit));
        Assert.False(sameEndpoint.Equals(differentEndpoint));
        Assert.False(sameEndpoint == differentUnit);
        Assert.True(sameEndpoint != differentUnit);
    }

    [Fact]
    public void EqualsObject_ReturnsFalseForNullAndDifferentType()
    {
        var key = new UnitPartitionKey(CreateEndpoint("endpoint"), "unit");

        Assert.False(key.Equals(null));
        Assert.False(key.Equals("unit"));
    }

    private static Endpoint CreateEndpoint(string displayName)
    {
        return new Endpoint(
            static _ => Task.CompletedTask,
            new EndpointMetadataCollection(),
            displayName);
    }
}
