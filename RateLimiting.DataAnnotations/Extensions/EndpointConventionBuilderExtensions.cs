using Microsoft.AspNetCore.RateLimiting;
using RateLimiting.DataAnnotations;
using RateLimiting.DataAnnotations.Metadatas;
using System;
using System.Linq;

namespace Microsoft.AspNetCore.Builder
{
    /// <summary>
    /// 提供用于配置端点上的限流策略和约定的扩展方法。
    /// </summary>
    public static class EndpointConventionBuilderExtensions
    {
        /// <summary>
        /// 将单位限流器约定添加到 <see cref="IEndpointConventionBuilder"/>。
        /// </summary>
        /// <param name="builder">要添加约定的 <see cref="IEndpointConventionBuilder"/>。</param>
        /// <returns>添加了约定的 <see cref="IEndpointConventionBuilder"/>。</returns>
        public static IEndpointConventionBuilder AddRateLimiterDataAnnotations(this IEndpointConventionBuilder builder)
        {
            builder.Add(endpoint =>
            {
                var limiterMetadata = endpoint.Metadata.OfType<IRateLimiterMetadata>().ToArray();
                if (limiterMetadata.Length == 0)
                {
                    return;
                }

                if (limiterMetadata.Length > 1)
                {
                    throw new InvalidOperationException("Only one rate limiter policy can be applied to an endpoint.");
                }

                RateLimiter.ValidateOptions(limiterMetadata[0]);

                var rateLimitingAttribute = endpoint.Metadata.OfType<EnableRateLimitingAttribute>().FirstOrDefault();
                if (rateLimitingAttribute != null)
                {
                    endpoint.Metadata.Remove(rateLimitingAttribute);
                }

                var policyName = nameof(IRateLimiterMetadata);
                endpoint.Metadata.Add(new EnableRateLimitingAttribute(policyName));
            });

            return builder;
        }

    }
}
