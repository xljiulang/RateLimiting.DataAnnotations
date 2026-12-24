## RateLimiting.DataAnnotations
在Asp.netCore中使用Attribute来描述限流。

### Nuget
[RateLimiting.DataAnnotations](https://www.nuget.org/packages/RateLimiting.DataAnnotations)

### 如何使用
#### 服务注册和使用中间件
```c#
public static void Main(string[] args)
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddControllers();
    // 注册限流的DataAnnotations
    builder.Services.AddRateLimiterDataAnnotations((context, cancellationToken) =>
    {
        var unit = context.HttpContext.Features.Get<IRateLimiterUnitFeature>()?.Unit;
        context.HttpContext.Response.Headers.TryAdd("X-RateLimit-Unit", unit);
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        return ValueTask.CompletedTask;
    });

    var app = builder.Build();

    app.UseRouting();

    // app.UseAuthentication();
    // app.UseAuthorization();

    // UseRateLimiterDataAnnotations必须在UseRateLimiter之前，否则RateLimiterUnit不生效
    app.UseRateLimiterDataAnnotations();
    app.UseRateLimiter();

    // 为Controller的endpoint添加DataAnnotations约定
    app.MapControllers().AddRateLimiterDataAnnotations();

    app.Run();
}
```

#### UnitNullHandling

`UnitNullHandling` 的默认值为 `UnitNullHandling.DisableRateLimiter`。当限流单元的值解析为 `null` 时，当前请求不会进入该限流器。

如需在单元值为 `null` 时仍参与限流，可以显式设置为 `UnitNullHandling.TreatAsEmptyUnit`，让这些请求共用空字符串单元：

```csharp
[RateLimiterUnit.FromForm(
    unitName: "id",
    UnitNullHandling = UnitNullHandling.TreatAsEmptyUnit)]
[RateLimiter.FixedWindow(permitLimit: 8, windowSeconds: 60)]
```

#### 单位读取和补充规则

- Header、Query 和 Form 字段包含多个值时，统一使用第一个值；字段不存在或没有任何值时返回 `null`。
- Fixed Window、Sliding Window 和 Token Bucket 始终自动补充许可或令牌。
- `RateLimiterUnit.FromBody` 保留完整的 JsonPath 匹配语义，并遵循当前 endpoint 的 `AllowTrailingCommas`、`ReadCommentHandling` 和 `MaxDepth` JSON 解析配置。
- `RateLimiterUnit.FromUser` 需要将 `UseAuthentication()` 配置在 `UseRateLimiterDataAnnotations()` 之前，并确保当前请求已经建立用户身份。
- 样例通过 `X-User` 请求头建立示例用户身份；`FromUser` 接口缺少该请求头时返回 401。

#### 为Action指定特性
```c#
[ApiController]
[Route("/api/[controller]")]
public class UsersController : ControllerBase
{
    [HttpGet("{id}")]
    [RateLimiterUnit.FromRoute(unitName: "id")]
    [RateLimiter.FixedWindow(permitLimit: 8, windowSeconds: 60)]
    public User Get(string id)
    {
        return new User { Id = id };
    }

    [HttpPost]
    [RateLimiterUnit.FromBody(unitName: "$.id")]
    [RateLimiter.SlidingWindow(permitLimit: 9, windowSeconds: 60, segmentsPerWindow: 10)]
    public User Post(User user)
    {  
        return user;
    }

    [HttpDelete("{id}")]
    [RateLimiterUnit.FromUser(unitName: ClaimTypes.NameIdentifier)]
    [RateLimiter.SlidingWindow(permitLimit: 10, windowSeconds: 60, segmentsPerWindow: 10)]
    public bool Delete(string id)
    {
        return true;
    }
}
```
