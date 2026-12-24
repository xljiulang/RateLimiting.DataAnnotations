using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;
using MvcJsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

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
    public async Task GetUnitAsync_UsesConfiguredMvcJsonSyntaxOptions()
    {
        var services = new ServiceCollection();
        services.Configure<MvcJsonOptions>(options =>
        {
            options.JsonSerializerOptions.AllowTrailingCommas = true;
            options.JsonSerializerOptions.ReadCommentHandling =
                System.Text.Json.JsonCommentHandling.Skip;
        });
        using var serviceProvider = services.BuildServiceProvider();
        var context = CreateContext("""/* comment */ {"unit":"42",}""");
        context.RequestServices = serviceProvider;
        context.SetEndpoint(CreateEndpoint(new ControllerActionDescriptor()));
        var attribute = new RateLimiterUnit.FromBodyAttribute("$.unit");

        Assert.Equal("42", await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task GetUnitAsync_UsesConfiguredMinimalApiJsonSyntaxOptions()
    {
        var services = new ServiceCollection();
        services.Configure<HttpJsonOptions>(options =>
        {
            options.SerializerOptions.AllowTrailingCommas = true;
            options.SerializerOptions.ReadCommentHandling =
                System.Text.Json.JsonCommentHandling.Skip;
        });
        using var serviceProvider = services.BuildServiceProvider();
        var context = CreateContext("""/* comment */ {"unit":"42",}""");
        context.RequestServices = serviceProvider;
        context.SetEndpoint(CreateEndpoint());
        var attribute = new RateLimiterUnit.FromBodyAttribute("$.unit");

        Assert.Equal("42", await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task GetUnitAsync_UsesConfiguredJsonMaxDepth()
    {
        var services = new ServiceCollection();
        services.Configure<HttpJsonOptions>(options =>
            options.SerializerOptions.MaxDepth = 1);
        using var serviceProvider = services.BuildServiceProvider();
        var context = CreateContext("""{"root":{"unit":"42"}}""");
        context.RequestServices = serviceProvider;
        context.SetEndpoint(CreateEndpoint());
        var attribute = new RateLimiterUnit.FromBodyAttribute("$.root.unit");

        Assert.Null(await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task GetUnitAsync_PrefersEndpointJsonOptionsOverServiceDefaults()
    {
        var services = new ServiceCollection();
        services.Configure<HttpJsonOptions>(options =>
            options.SerializerOptions.AllowTrailingCommas = true);
        using var serviceProvider = services.BuildServiceProvider();
        var context = CreateContext("""{"unit":"42",}""");
        context.RequestServices = serviceProvider;
        context.SetEndpoint(CreateEndpoint(new System.Text.Json.JsonSerializerOptions()));
        var attribute = new RateLimiterUnit.FromBodyAttribute("$.unit");

        Assert.Null(await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task GetUnitAsync_PropagatesNonJsonReadExceptions()
    {
        var context = new DefaultHttpContext
        {
            Request =
            {
                Body = new ThrowingReadStream()
            }
        };
        var attribute = new RateLimiterUnit.FromBodyAttribute("$.unit");

        await Assert.ThrowsAsync<IOException>(
            async () => await attribute.GetUnitAsync(context));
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

    private static Endpoint CreateEndpoint(params object[] metadata)
    {
        return new Endpoint(
            static _ => Task.CompletedTask,
            new EndpointMetadataCollection(metadata),
            "endpoint");
    }

    private sealed class ThrowingReadStream : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            throw new IOException("Stream read failed.");
        }

        public override ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            return ValueTask.FromException<int>(
                new IOException("Stream read failed."));
        }

        public override Task<int> ReadAsync(
            byte[] buffer,
            int offset,
            int count,
            CancellationToken cancellationToken)
        {
            return Task.FromException<int>(
                new IOException("Stream read failed."));
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }
    }
}
