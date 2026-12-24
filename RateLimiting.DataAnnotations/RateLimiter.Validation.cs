using RateLimiting.DataAnnotations.Metadatas;
using System;
using System.Threading.RateLimiting;

namespace RateLimiting.DataAnnotations
{
    public abstract partial class RateLimiter
    {
        internal static void ValidateOptions(IRateLimiterMetadata metadata)
        {
            switch (metadata)
            {
                case RateLimiter.FixedWindowAttribute fixedWindow:
                    ValidatePositive(fixedWindow.PermitLimit, nameof(fixedWindow.PermitLimit));
                    ValidatePositive(fixedWindow.WindowSeconds, nameof(fixedWindow.WindowSeconds));
                    ValidateNonNegative(fixedWindow.QueueLimit, nameof(fixedWindow.QueueLimit));
                    ValidateQueueProcessingOrder(
                        fixedWindow.QueueProcessingOrder,
                        nameof(fixedWindow.QueueProcessingOrder));
                    break;

                case RateLimiter.SlidingWindowAttribute slidingWindow:
                    ValidatePositive(slidingWindow.PermitLimit, nameof(slidingWindow.PermitLimit));
                    ValidatePositive(slidingWindow.WindowSeconds, nameof(slidingWindow.WindowSeconds));
                    ValidatePositive(
                        slidingWindow.SegmentsPerWindow,
                        nameof(slidingWindow.SegmentsPerWindow));
                    ValidateNonNegative(slidingWindow.QueueLimit, nameof(slidingWindow.QueueLimit));
                    ValidateQueueProcessingOrder(
                        slidingWindow.QueueProcessingOrder,
                        nameof(slidingWindow.QueueProcessingOrder));
                    break;

                case RateLimiter.TokenBucketAttribute tokenBucket:
                    ValidatePositive(tokenBucket.TokenLimit, nameof(tokenBucket.TokenLimit));
                    ValidatePositive(tokenBucket.TokensPerPeriod, nameof(tokenBucket.TokensPerPeriod));
                    ValidatePositive(
                        tokenBucket.ReplenishmentPeriodSeconds,
                        nameof(tokenBucket.ReplenishmentPeriodSeconds));
                    ValidateNonNegative(tokenBucket.QueueLimit, nameof(tokenBucket.QueueLimit));
                    ValidateQueueProcessingOrder(
                        tokenBucket.QueueProcessingOrder,
                        nameof(tokenBucket.QueueProcessingOrder));
                    break;

                case RateLimiter.ConcurrencyAttribute concurrency:
                    ValidatePositive(concurrency.PermitLimit, nameof(concurrency.PermitLimit));
                    ValidateNonNegative(concurrency.QueueLimit, nameof(concurrency.QueueLimit));
                    ValidateQueueProcessingOrder(
                        concurrency.QueueProcessingOrder,
                        nameof(concurrency.QueueProcessingOrder));
                    break;
            }
        }

        private static void ValidatePositive(int value, string parameterName)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "The value must be greater than 0.");
            }
        }

        private static void ValidateNonNegative(int value, string parameterName)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "The value must be greater than or equal to 0.");
            }
        }

        private static void ValidateQueueProcessingOrder(
            QueueProcessingOrder value,
            string parameterName)
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "The value is not a supported QueueProcessingOrder.");
            }
        }
    }
}
