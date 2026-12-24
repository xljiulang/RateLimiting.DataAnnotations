using System.Text;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace RateLimiting.DataAnnotations.Tests;

public class RateLimiterUnitFromBodyAttributeTests
{
    [Theory]
    [InlineData("""{"unit":"42"}""", "42")]
    [InlineData("""{"unit":42}""", "42")]
    [InlineData("""{"unit":true}""", "true")]
    [InlineData("""{"unit":false}""", "false")]
    [InlineData("""{"unit":null}""", null)]
    [InlineData("""{"other":"42"}""", null)]
    [InlineData("""{"unit":{}}""", null)]
    [InlineData("""{"unit":[]}""", null)]
    public async Task GetUnitAsync_ReadsSupportedJsonValues(string json, string? expected)
    {
        var context = CreateContext(json);
        var attribute = new RateLimiterUnit.FromBodyAttribute("$.unit");

        var unit = await attribute.GetUnitAsync(context);

        Assert.Equal(expected, unit);
    }

    [Fact]
    public async Task GetUnitAsync_ReturnsNullForMalformedJson()
    {
        var context = CreateContext("{");
        var attribute = new RateLimiterUnit.FromBodyAttribute("$.unit");

        Assert.Null(await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task GetUnitAsync_RestoresBodyPositionAndLeavesBodyReadable()
    {
        const string json = """{"unit":"42"}""";
        var context = CreateContext(json);
        var attribute = new RateLimiterUnit.FromBodyAttribute("$.unit");

        _ = await attribute.GetUnitAsync(context);

        Assert.Equal(0, context.Request.Body.Position);
        using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
        Assert.Equal(json, await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task GetUnitAsync_PropagatesRequestCancellation()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();
        var context = CreateContext("""{"unit":"42"}""", cancellationSource.Token);
        var attribute = new RateLimiterUnit.FromBodyAttribute("$.unit");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await attribute.GetUnitAsync(context));
    }

    [Fact]
    public void Constructor_RejectsNonSingularJsonPath()
    {
        Assert.Throws<ArgumentException>(
            () => new RateLimiterUnit.FromBodyAttribute("$.items[*]"));
    }

    private static DefaultHttpContext CreateContext(
        string json,
        CancellationToken cancellationToken = default)
    {
        return new DefaultHttpContext
        {
            RequestAborted = cancellationToken,
            Request =
            {
                Body = new MemoryStream(Encoding.UTF8.GetBytes(json))
            }
        };
    }
}
