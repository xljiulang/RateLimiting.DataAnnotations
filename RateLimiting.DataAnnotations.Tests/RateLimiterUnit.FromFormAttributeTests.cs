using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace RateLimiting.DataAnnotations.Tests;

public class RateLimiterUnitFromFormAttributeTests
{
    [Fact]
    public async Task GetUnitAsync_ObservesRequestAbortedToken()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        var context = CreateContext(new FormCollection(new Dictionary<string, StringValues>
        {
            ["unit"] = "42"
        }));
        context.RequestAborted = cancellationSource.Token;

        var attribute = new RateLimiterUnit.FromFormAttribute("unit");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await attribute.GetUnitAsync(context));
    }

    [Fact]
    public async Task GetUnitAsync_ReturnsFirstFormFieldValue()
    {
        var context = CreateContext(new FormCollection(new Dictionary<string, StringValues>
        {
            ["unit"] = new StringValues(["42", "43"])
        }));
        var attribute = new RateLimiterUnit.FromFormAttribute("unit");

        var unit = await attribute.GetUnitAsync(context);

        Assert.Equal("42", unit);
    }

    [Fact]
    public async Task GetUnitAsync_ReturnsNullWhenFormFieldIsMissing()
    {
        var context = CreateContext(new FormCollection(new Dictionary<string, StringValues>
        {
            ["other"] = "42"
        }));
        var attribute = new RateLimiterUnit.FromFormAttribute("unit");

        var unit = await attribute.GetUnitAsync(context);

        Assert.Null(unit);
    }

    [Fact]
    public async Task GetUnitAsync_ReturnsNullWhenFormFieldHasNoValues()
    {
        var context = CreateContext(new FormCollection(new Dictionary<string, StringValues>
        {
            ["unit"] = StringValues.Empty
        }));
        var attribute = new RateLimiterUnit.FromFormAttribute("unit");

        var unit = await attribute.GetUnitAsync(context);

        Assert.Null(unit);
    }

    private static DefaultHttpContext CreateContext(IFormCollection form)
    {
        var context = new DefaultHttpContext();
        context.Features.Set<IFormFeature>(new FormFeatureStub(form));
        return context;
    }

    private sealed class FormFeatureStub(IFormCollection form) : IFormFeature
    {
        public IFormCollection? Form { get; set; }

        public bool HasFormContentType => true;

        public IFormCollection ReadForm()
        {
            throw new NotSupportedException("GetUnitAsync should read the form asynchronously.");
        }

        public Task<IFormCollection> ReadFormAsync(CancellationToken cancellationToken = default)
        {
            return cancellationToken.IsCancellationRequested
                ? Task.FromCanceled<IFormCollection>(cancellationToken)
                : Task.FromResult(form);
        }
    }
}
