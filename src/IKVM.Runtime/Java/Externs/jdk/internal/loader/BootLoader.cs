using System;

using IKVM.Runtime;
using IKVM.Runtime.Accessors.Java.Lang;

namespace IKVM.Java.Externs.jdk.@internal.loader
{

    static class BootLoader
    {

#if !FIRST_PASS
        static ModuleAccessor moduleAccessor;
#endif

        public static global::java.lang.Class loadClassOrNull(string name)
        {
            if (string.IsNullOrEmpty(name) || name[0] == '[' || name.IndexOf('/') >= 0)
                return null;

            return IKVM.Java.Externs.java.lang.ClassLoader.findBootstrapClass(null, name);
        }

        public static void setBootLoaderUnnamedModule0(object module)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            if (module == null)
                throw new global::java.lang.NullPointerException("module");

            var accessor = JVM.Internal.BaseAccessors.Get(ref moduleAccessor);
            if (accessor.GetName(module) != null || accessor.GetLoader(module) != null)
                throw new global::java.lang.IllegalArgumentException("Expected an unnamed bootstrap module.");

            JVM.Context.ClassLoaderFactory.GetBootstrapClassLoader().JavaModules.SetBootUnnamedModule(module);
#endif
        }

    }

}
