using System;

namespace IKVM.Java.Externs.jdk.@internal.misc
{

    static class VM
    {

        static readonly long unixEpochTicks = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).Ticks;

        public static void initialize()
        {
            // IKVM binds getNanoTimeAdjustment during import.
        }

        public static void initializeFromArchive(global::java.lang.Class type)
        {
            // IKVM has no HotSpot shared heap. The Java initializer creates the values normally.
        }

        public static long getNanoTimeAdjustment(long offsetSeconds)
        {
            const long maximumDifferenceSeconds = 1L << 32;
            var elapsedTicks = DateTime.UtcNow.Ticks - unixEpochTicks;
            var epochSeconds = Math.DivRem(elapsedTicks, TimeSpan.TicksPerSecond, out var remainingTicks);

            if (offsetSeconds <= epochSeconds - maximumDifferenceSeconds || offsetSeconds >= epochSeconds + maximumDifferenceSeconds)
                return -1;

            return (epochSeconds - offsetSeconds) * 1_000_000_000 + remainingTicks * 100;
        }

    }

}
