using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace RateLimiting.DataAnnotations.Tests;

public class RateLimiterUnitSourcesTests
{
    [Fact]
    public async Task FromHeader_ReturnsHeaderValue()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["unit"] = "42";
        var attribute = new RateLimiterUnit.FromHeaderAttribute("unit");

        Assert.Equal("42", await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task FromHeader_ReturnsNullWhenHeaderIsMissing()
    {
        var attribute = new RateLimiterUnit.FromHeaderAttribute("unit");

        Assert.Null(await attribute.GetUnitAsync(new DefaultHttpContext()));
    }

    [Fact]
    public async Task FromHeader_ReturnsFirstValueWhenHeaderHasMultipleValues()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["unit"] = new[] { "42", "43" };
        var attribute = new RateLimiterUnit.FromHeaderAttribute("unit");

        Assert.Equal("42", await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task FromQuery_ReturnsQueryValue()
    {
        var context = new DefaultHttpContext();
        context.Request.QueryString = new QueryString("?unit=42");
        var attribute = new RateLimiterUnit.FromQueryAttribute("unit");

        Assert.Equal("42", await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task FromQuery_ReturnsNullWhenQueryValueIsMissing()
    {
        var attribute = new RateLimiterUnit.FromQueryAttribute("unit");

        Assert.Null(await attribute.GetUnitAsync(new DefaultHttpContext()));
    }

    [Fact]
    public async Task FromQuery_ReturnsFirstValueWhenQueryHasMultipleValues()
    {
        var context = new DefaultHttpContext();
        context.Request.QueryString = new QueryString("?unit=42&unit=43");
        var attribute = new RateLimiterUnit.FromQueryAttribute("unit");

        Assert.Equal("42", await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task FromRoute_ReturnsRouteValue()
    {
        var context = new DefaultHttpContext();
        context.Request.RouteValues["unit"] = "42";
        var attribute = new RateLimiterUnit.FromRouteAttribute("unit");

        Assert.Equal("42", await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task FromRoute_ReturnsNullWhenRouteValueIsMissing()
    {
        var attribute = new RateLimiterUnit.FromRouteAttribute("unit");

        Assert.Null(await attribute.GetUnitAsync(new DefaultHttpContext()));
    }

    [Fact]
    public async Task FromUser_ReturnsClaimValue()
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("unit", "42")]))
        };
        var attribute = new RateLimiterUnit.FromUserAttribute("unit");

        Assert.Equal("42", await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task FromUser_ReturnsNullWhenClaimIsMissing()
    {
        var attribute = new RateLimiterUnit.FromUserAttribute("unit");

        Assert.Null(await attribute.GetUnitAsync(new DefaultHttpContext()));
    }

    [Fact]
    public async Task FromRemoteIPAddress_ReturnsAddress()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");
        var attribute = new RateLimiterUnit.FromRemoteIPAddressAttribute();

        Assert.Equal("203.0.113.10", await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task FromRemoteIPAddress_ReturnsNullWhenAddressIsMissing()
    {
        var attribute = new RateLimiterUnit.FromRemoteIPAddressAttribute();

        Assert.Null(await attribute.GetUnitAsync(new DefaultHttpContext()));
    }
}
