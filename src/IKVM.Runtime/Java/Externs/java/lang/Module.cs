using System;

using IKVM.Runtime;
using IKVM.Runtime.Accessors.Java.Lang;

namespace IKVM.Java.Externs.java.lang
{

    static class Module
    {

#if !FIRST_PASS
        static ModuleAccessor moduleAccessor;
#endif

        public static void defineModule0(object module, bool isOpen, string version, string location, string[] packages)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            if (module == null)
                throw new global::java.lang.NullPointerException("module");

            var accessor = JVM.Internal.BaseAccessors.Get(ref moduleAccessor);
            var name = accessor.GetName(module);
            var loader = accessor.GetLoader(module);
            if (name == null || (name == RuntimeJavaModules.JavaBase && (loader != null || isOpen)))
                throw new global::java.lang.IllegalArgumentException("Invalid module definition.");

            JVM.Context.ClassLoaderFactory.GetClassLoaderWrapper(loader).JavaModules.Define(name, module, packages ?? Array.Empty<string>());
#endif
        }

    }

}
