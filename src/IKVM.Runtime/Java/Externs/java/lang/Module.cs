using System;

using IKVM.Runtime;
using IKVM.Runtime.Accessors.Java.Lang;

namespace IKVM.Java.Externs.java.lang
{

    static class Module
    {

#if !FIRST_PASS
        static ModuleAccessor moduleAccessor;
        static ModuleAccessor ModuleAccessor => JVM.Internal.BaseAccessors.Get(ref moduleAccessor);

        static RuntimeJavaModules.Definition GetDefinition(object module)
        {
            if (module == null)
                throw new global::java.lang.NullPointerException("module");

            var name = ModuleAccessor.GetName(module);
            var loader = JVM.Context.ClassLoaderFactory.GetClassLoaderWrapper(ModuleAccessor.GetLoader(module));
            if (name == null)
            {
                if (loader.GetUnnamedJavaModule() == module)
                    return null;
            }
            else
            {
                var definition = loader.JavaModules.FindNamedModule(name);
                if (definition?.Module == module)
                    return definition;
            }

            throw new global::java.lang.IllegalArgumentException("The module is not registered with its defining loader.");
        }

        static void AddExport(object module, string package, RuntimeJavaModules.ExportTarget kind, object target)
        {
            if (package == null)
                throw new global::java.lang.NullPointerException("package");

            var definition = GetDefinition(module);
            if (definition == null || definition.ExportsAllPackages)
                return;

            if (kind == RuntimeJavaModules.ExportTarget.Module)
                GetDefinition(target);

            definition.AddExport(package, kind, target);
        }
#endif

        public static void defineModule0(object module, bool isOpen, string version, string location, string[] packages)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            if (module == null)
                throw new global::java.lang.NullPointerException("module");

            var name = ModuleAccessor.GetName(module);
            var loader = ModuleAccessor.GetLoader(module);
            if (name == null || (name == RuntimeJavaModules.JavaBase && (loader != null || isOpen)))
                throw new global::java.lang.IllegalArgumentException("Invalid module definition.");

            JVM.Context.ClassLoaderFactory.GetClassLoaderWrapper(loader).JavaModules.Define(name, module, isOpen, packages ?? Array.Empty<string>());
#endif
        }

        public static void addReads0(object module, object target)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            var definition = GetDefinition(module);
            if (target != null)
                GetDefinition(target);

            definition?.AddRead(target);
#endif
        }

        public static void addExports0(object module, string package, object target)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            if (target == null)
                throw new global::java.lang.NullPointerException("target");

            AddExport(module, package, RuntimeJavaModules.ExportTarget.Module, target);
#endif
        }

        public static void addExportsToAll0(object module, string package)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            AddExport(module, package, RuntimeJavaModules.ExportTarget.AllModules, null);
#endif
        }

        public static void addExportsToAllUnnamed0(object module, string package)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            AddExport(module, package, RuntimeJavaModules.ExportTarget.AllUnnamedModules, null);
#endif
        }

    }

}
