using LegacySignal = IKVM.Java.Externs.sun.misc.Signal;

namespace IKVM.Java.Externs.jdk.@internal.misc
{

    static class Signal
    {

        public static int findSignal0(string name) => LegacySignal.findSignal(name);

        public static long handle0(int signal, long handler) => LegacySignal.handle0(signal, handler);

    }

}
