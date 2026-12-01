using System;

namespace IKVM.Java.Externs.java.lang
{

    static class StringUTF16
    {

        public static bool isBigEndian() => !BitConverter.IsLittleEndian;

    }

}
