using System;
using System.Runtime.InteropServices;

using IKVM.Runtime;

using LegacyUnsafe = IKVM.Java.Externs.sun.misc.Unsafe;

namespace IKVM.Java.Externs.jdk.@internal.misc
{

    /// <summary>
    /// Bridges OpenJDK 11 Unsafe operations to IKVM's object and machine layout.
    /// </summary>
    static class Unsafe
    {

        public static void registerNatives() => LegacyUnsafe.registerNatives();

        public static long objectFieldOffset1(object self, global::java.lang.Class declaringClass, string name)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            foreach (var field in RuntimeJavaType.FromClass(declaringClass).GetFields())
                if (field.Name == name)
                    return (long)field.Cookie;

            throw new global::java.lang.InternalError();
#endif
        }

        public static int arrayBaseOffset0(object self, global::java.lang.Class arrayClass) =>
            LegacyUnsafe.arrayBaseOffset(self, arrayClass);

        public static int arrayIndexScale0(object self, global::java.lang.Class arrayClass) =>
            LegacyUnsafe.arrayIndexScale(self, arrayClass);

        public static int addressSize0(object self) => LegacyUnsafe.addressSize(self);

        public static bool isBigEndian0(object self) => !BitConverter.IsLittleEndian;

        public static bool unalignedAccess0(object self) =>
            RuntimeInformation.ProcessArchitecture is Architecture.X86 or Architecture.X64;

        public static void loadFence(object self) => LegacyUnsafe.loadFence(self);

        public static void storeFence(object self) => LegacyUnsafe.storeFence(self);

        public static void fullFence(object self) => LegacyUnsafe.fullFence(self);

        public static bool compareAndSetInt(object self, object target, long offset, int expected, int value) =>
            LegacyUnsafe.compareAndSwapInt(self, target, offset, expected, value);

        public static bool compareAndSetLong(object self, object target, long offset, long expected, long value) =>
            LegacyUnsafe.compareAndSwapLong(self, target, offset, expected, value);

        public static bool compareAndSetObject(object self, object target, long offset, object expected, object value) =>
            LegacyUnsafe.compareAndSwapObject(self, target, offset, expected, value);

        public static int getIntVolatile(object self, object target, long offset) =>
            LegacyUnsafe.getIntVolatile(self, target, offset);

        public static object getObjectVolatile(object self, object target, long offset) =>
            LegacyUnsafe.getObjectVolatile(self, target, offset);

        public static void putObjectVolatile(object self, object target, long offset, object value) =>
            LegacyUnsafe.putObjectVolatile(self, target, offset, value);

    }

}
