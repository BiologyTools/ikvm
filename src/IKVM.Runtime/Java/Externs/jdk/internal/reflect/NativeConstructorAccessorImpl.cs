using System;

using IKVM.Runtime;

using LegacyReflectionFactory = IKVM.Java.Externs.sun.reflect.ReflectionFactory;

namespace IKVM.Java.Externs.jdk.@internal.reflect
{

    static class NativeConstructorAccessorImpl
    {

        public static object newInstance0(global::java.lang.reflect.Constructor constructor, object[] arguments)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            var method = RuntimeJavaMethod.FromExecutable(constructor);
            method.Link();
            method.ResolveMethod();
            method.DeclaringType.RunClassInit();
            return LegacyReflectionFactory.InvokeConstructor(method, arguments);
#endif
        }

    }

}
