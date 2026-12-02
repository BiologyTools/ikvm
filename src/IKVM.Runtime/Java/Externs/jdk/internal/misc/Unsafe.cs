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

        public static int pageSize(object self) => LegacyUnsafe.pageSize(self);

        public static long allocateMemory0(object self, long bytes) => LegacyUnsafe.allocateMemory(self, bytes);

        public static long reallocateMemory0(object self, long address, long bytes) =>
            LegacyUnsafe.reallocateMemory(self, address, bytes);

        public static void freeMemory0(object self, long address) => LegacyUnsafe.freeMemory(self, address);

        public static void copyMemory0(object self, object source, long sourceOffset, object destination, long destinationOffset, long bytes) =>
            LegacyUnsafe.copyMemory(self, source, sourceOffset, destination, destinationOffset, bytes);

        public static void setMemory0(object self, object target, long offset, long bytes, byte value) =>
            LegacyUnsafe.setMemory(self, target, offset, bytes, value);

        public static void ensureClassInitialized0(object self, global::java.lang.Class type) =>
            LegacyUnsafe.ensureClassInitialized(self, type);

        public static bool shouldBeInitialized0(object self, global::java.lang.Class type) =>
            LegacyUnsafe.shouldBeInitialized(self, type);

        public static global::java.lang.Class defineClass0(object self, string name, byte[] bytes, int offset,
            int length, global::java.lang.ClassLoader loader, global::java.security.ProtectionDomain protectionDomain) =>
            IKVM.Java.Externs.java.lang.ClassLoader.defineClass1(loader, name?.Replace('/', '.'), bytes, offset, length, protectionDomain, null);

        public static global::java.lang.Class defineAnonymousClass0(object self, global::java.lang.Class host, byte[] bytes, object[] patches) =>
            LegacyUnsafe.defineAnonymousClass(self, host, bytes, patches);

        public static object allocateInstance(object self, global::java.lang.Class type) =>
            LegacyUnsafe.allocateInstance(self, type);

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

        public static long getLongVolatile(object self, object target, long offset) =>
            LegacyUnsafe.getLongVolatile(self, target, offset);

        public static byte getByte(object self, object target, long offset) => LegacyUnsafe.getByte(self, target, offset);

        public static void putByte(object self, object target, long offset, byte value) =>
            LegacyUnsafe.putByte(self, target, offset, value);

        public static int getInt(object self, object target, long offset) => LegacyUnsafe.getInt(self, target, offset);

        public static long getLong(object self, object target, long offset) => LegacyUnsafe.getLong(self, target, offset);

        public static void putLong(object self, object target, long offset, long value) =>
            LegacyUnsafe.putLong(self, target, offset, value);

        public static void putChar(object self, object target, long offset, char value) =>
            LegacyUnsafe.putChar(self, target, offset, value);

        public static object getObject(object self, object target, long offset) =>
            LegacyUnsafe.getObject(self, target, offset);

        public static void putObject(object self, object target, long offset, object value) =>
            LegacyUnsafe.putObject(self, target, offset, value);

        public static object getObjectVolatile(object self, object target, long offset) =>
            LegacyUnsafe.getObjectVolatile(self, target, offset);

        public static void putObjectVolatile(object self, object target, long offset, object value) =>
            LegacyUnsafe.putObjectVolatile(self, target, offset, value);

    }

}
