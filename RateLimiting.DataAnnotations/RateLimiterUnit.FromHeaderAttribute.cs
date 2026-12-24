using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace RateLimiting.DataAnnotations
{
    partial class RateLimiterUnit
    {
        /// <summary>
        /// 指定限流单元单位来源是Header的特性。
        /// </summary>
        public class FromHeaderAttribute : RateLimiterUnit
        {
            /// <summary>
            /// 获取请求头中表示限流单元的键名。
            /// </summary>
            public string UnitName { get; }

            /// <summary>
            /// 限流单元单位来源是Header的特性。
            /// </summary>
            /// <param name="unitName">请求头中表示限流单元的键名。</param>
            public FromHeaderAttribute(string unitName)
            {
                UnitName = unitName;
            }

            /// <inheritdoc></inheritdoc>/>
            public override ValueTask<string?> GetUnitAsync(HttpContext context)
            {
                var unit = context.Request.Headers.TryGetValue(UnitName, out var unitValue)
                    ? RateLimiterUnit.GetFirstValue(unitValue)
                    : null;
                return ValueTask.FromResult(unit);
            }
        }
    }
}
