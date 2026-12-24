using System;
using System.Threading.RateLimiting;

namespace RateLimiting.DataAnnotations
{
    partial class RateLimiter
    {
        /// <summary>
        /// 定义滑动窗口限流器的特性。
        /// </summary>
        public class SlidingWindowAttribute : RateLimiter
        {
            /// <summary>
            /// 获取滑动窗口限流器的许可限制。
            /// </summary>
            public int PermitLimit { get; }

            /// <summary>
            /// 获取滑动窗口限流器的窗口持续时间（秒）。
            /// </summary>
            public int WindowSeconds { get; }

            /// <summary>
            /// 获取滑动窗口限流器的每个窗口的段数。
            /// </summary>
            public int SegmentsPerWindow { get; }

            /// <summary>
            /// 获取或设置滑动窗口限流器的队列处理顺序。
            /// </summary>
            public QueueProcessingOrder QueueProcessingOrder { get; set; } = QueueProcessingOrder.OldestFirst;

            /// <summary>
            /// 获取或设置滑动窗口限流器的队列限制。
            /// </summary>
            public int QueueLimit { get; set; }

            /// <summary>
            /// 初始化 <see cref="SlidingWindowAttribute"/> 类的新实例。
            /// </summary>
            /// <param name="permitLimit">滑动窗口限流器的许可限制。</param>
            /// <param name="windowSeconds">滑动窗口限流器的窗口持续时间（秒）。</param>
            /// <param name="segmentsPerWindow">滑动窗口限流器的每个窗口的段数。</param>
            public SlidingWindowAttribute(int permitLimit, int windowSeconds, int segmentsPerWindow)
            {
                RateLimiter.ValidatePositive(
                    permitLimit,
                    nameof(permitLimit));
                RateLimiter.ValidatePositive(
                    windowSeconds,
                    nameof(windowSeconds));
                RateLimiter.ValidatePositive(
                    segmentsPerWindow,
                    nameof(segmentsPerWindow));
                PermitLimit = permitLimit;
                WindowSeconds = windowSeconds;
                SegmentsPerWindow = segmentsPerWindow;
            }

            /// <summary>
            /// 根据指定的单位获取滑动窗口限流器的选项。
            /// </summary>
            /// <param name="key">单元分区键。</param>
            /// <returns>滑动窗口限流器的选项。</returns>
            public sealed override RateLimitPartition<UnitPartitionKey> GetPartition(UnitPartitionKey key)
            {
                return RateLimitPartition.GetSlidingWindowLimiter(key, GetLimiterOptions);
            }


            /// <inheritdoc></inheritdoc>/>
            protected virtual SlidingWindowRateLimiterOptions GetLimiterOptions(UnitPartitionKey key)
            {
                RateLimiter.ValidateOptions(this);
                return new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = PermitLimit,
                    Window = TimeSpan.FromSeconds(WindowSeconds),
                    SegmentsPerWindow = SegmentsPerWindow,
                    AutoReplenishment = true,
                    QueueLimit = QueueLimit,
                    QueueProcessingOrder = QueueProcessingOrder
                };
            }
        }
    }
}
