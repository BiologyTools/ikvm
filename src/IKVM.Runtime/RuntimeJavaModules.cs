using System;
using System.Collections.Generic;

namespace IKVM.Runtime
{

#if !FIRST_PASS && !IMPORTER && !EXPORTER

    /// <summary>
    /// Records Java 11 module definitions for one defining class loader.
    /// </summary>
    sealed class RuntimeJavaModules
    {

        internal const string JavaBase = "java.base";

        readonly object sync = new();
        readonly Dictionary<string, object> modules = new(StringComparer.Ordinal);
        readonly Dictionary<string, object> packages = new(StringComparer.Ordinal);
        object unnamedModule;

        internal object UnnamedModule
        {
            get
            {
                lock (sync)
                    return unnamedModule;
            }
        }

        internal void SetBootUnnamedModule(object module)
        {
            lock (sync)
            {
                if (unnamedModule != null && unnamedModule != module)
                    throw new java.lang.IllegalStateException("The bootstrap loader already has an unnamed module.");

                unnamedModule = module;
            }
        }

        internal void Define(string name, object module, string[] packageNames)
        {
            lock (sync)
            {
                if (modules.ContainsKey(name))
                    throw new java.lang.IllegalStateException($"Module {name} is already defined.");

                var uniquePackages = new HashSet<string>(StringComparer.Ordinal);
                foreach (var package in packageNames)
                {
                    if (string.IsNullOrEmpty(package) || !uniquePackages.Add(package) || packages.ContainsKey(package))
                        throw new java.lang.IllegalStateException($"Package {package} cannot be defined in module {name}.");
                }

                modules.Add(name, module);
                foreach (var package in packageNames)
                    packages.Add(package, module);
            }
        }

        internal object FindModuleForClass(RuntimeJavaType type)
        {
            lock (sync)
            {
                if (type.IsPrimitive)
                    return modules.TryGetValue(JavaBase, out var javaBase) ? javaBase : null;

                var name = type.Name;
                var separator = name?.LastIndexOf('.') ?? -1;
                return separator >= 0 && packages.TryGetValue(name.Substring(0, separator), out var module) ? module : null;
            }
        }

    }

#endif

}
