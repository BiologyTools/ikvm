using System;
using System.Diagnostics;

namespace IKVM.Java.Externs.jdk.@internal.perf
{

    static class Perf
    {

        public static void registerNatives()
        {
            // IKVM binds these methods during import.
        }

        public static object createLong(object self, string name, int variability, int units, long value)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            var buffer = global::java.nio.ByteBuffer.allocate(sizeof(long));
            buffer.order(global::java.nio.ByteOrder.nativeOrder());
            buffer.putLong(0, value);
            return buffer;
#endif
        }

        public static long highResCounter(object self) => Stopwatch.GetTimestamp();

        public static long highResFrequency(object self) => Stopwatch.Frequency;

    }

}
