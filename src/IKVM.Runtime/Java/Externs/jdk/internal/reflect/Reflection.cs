using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

using IKVM.Attributes;
using IKVM.Runtime;

using LegacyReflection = IKVM.Java.Externs.sun.reflect.Reflection;

namespace IKVM.Java.Externs.jdk.@internal.reflect
{

    static class Reflection
    {

        public static global::java.lang.Class getCallerClass() => LegacyReflection.getCallerClass();

        public static int getClassAccessFlags(global::java.lang.Class type) => LegacyReflection.getClassAccessFlags(type);

        /// <summary>
        /// Finds the caller of a caller-sensitive Java method that cannot carry an implicit CallerID.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static global::java.lang.Class getCallerClassForReflection()
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            // The importer preserves the calling Java frame, immediately above this helper.
            for (var depth = 2; ; depth++)
            {
                var method = new StackFrame(depth, false).GetMethod();
                if (method == null)
                    throw new global::java.lang.InternalError("Caller class unavailable");

                if (LegacyReflection.IsHideFromStackWalk(method) ||
                    (LegacyReflection.GetHideFromJavaFlags(method) & HideFromJavaFlags.StackTrace) != 0)
                    continue;

                var caller = JVM.Context.ClassLoaderFactory.GetJavaTypeFromType(method.DeclaringType);
                if (caller == null)
                    throw new global::java.lang.InternalError("Caller class unavailable");

                return (caller.Host ?? caller).ClassObject;
            }
#endif
        }

    }

}
