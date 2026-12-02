namespace IKVM.Java.Externs.jdk.@internal.reflect
{

    static class ConstantPool
    {

        public static int getSize0(object self, object pool) => ((object[])pool).Length;

        public static int getIntAt0(object self, object pool, int index) => Get<int>(pool, index);

        public static long getLongAt0(object self, object pool, int index) => Get<long>(pool, index);

        public static float getFloatAt0(object self, object pool, int index) => Get<float>(pool, index);

        public static double getDoubleAt0(object self, object pool, int index) => Get<double>(pool, index);

        public static string getUTF8At0(object self, object pool, int index) => Get<string>(pool, index);

        static T Get<T>(object pool, int index)
        {
            var entries = (object[])pool;
            if (index <= 0 || index >= entries.Length)
                throw new global::java.lang.IllegalArgumentException("Constant pool index is out of bounds.");

            if (entries[index] is not T value)
                throw new global::java.lang.IllegalArgumentException("Constant pool entry has the wrong type.");

            return value;
        }

    }

}
