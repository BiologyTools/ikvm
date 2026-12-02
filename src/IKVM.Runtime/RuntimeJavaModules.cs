using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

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
        readonly Dictionary<string, Definition> modules = new(StringComparer.Ordinal);
        readonly Dictionary<string, Definition> packages = new(StringComparer.Ordinal);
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

        internal void Define(string name, object module, bool isOpen, string[] packageNames)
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

                var definition = new Definition(name, module, isOpen, uniquePackages);
                modules.Add(name, definition);
                foreach (var package in packageNames)
                    packages.Add(package, definition);
            }
        }

        internal Definition FindNamedModule(string name)
        {
            lock (sync)
                return modules.TryGetValue(name, out var module) ? module : null;
        }

        internal Definition FindModuleForClass(RuntimeJavaType type)
        {
            lock (sync)
            {
                if (type.IsPrimitive)
                    return modules.TryGetValue(JavaBase, out var javaBase) ? javaBase : null;

                var package = GetPackageName(type);
                return package != null && packages.TryGetValue(package, out var module) ? module : null;
            }
        }

        internal static string GetPackageName(RuntimeJavaType type)
        {
            var name = type.Name;
            var separator = name?.LastIndexOf('.') ?? -1;
            return separator >= 0 ? name.Substring(0, separator) : null;
        }

        internal static bool CanAccessPublicType(RuntimeJavaType target, RuntimeJavaType caller)
        {
            if (target.IsArray)
                target = target.GetUltimateElementTypeWrapper();
            if (caller.IsArray)
                caller = caller.GetUltimateElementTypeWrapper();

            target = target.Host ?? target;
            caller = caller.Host ?? caller;
            if (target.IsPrimitive || target is RuntimeManagedJavaType)
                return true;

            var targetLoader = target.ClassLoader;
            var callerLoader = caller.ClassLoader;
            if (targetLoader == null || callerLoader == null)
                return true;

            var targetModule = targetLoader.FindNamedJavaModule(target);
            var callerModule = callerLoader.FindNamedJavaModule(caller);
            if (targetModule == callerModule)
                return true;

            if (callerModule != null && !callerModule.CanRead(targetModule, null)
                && (targetModule != null || !callerModule.CanRead(null, targetLoader.GetUnnamedJavaModule())))
                return false;

            if (targetModule == null)
                return true;

            var package = GetPackageName(target);
            return targetModule.IsExported(package, callerModule, null)
                || (callerModule == null && targetModule.IsExported(package, null, callerLoader.GetUnnamedJavaModule()));
        }

        internal enum ExportTarget
        {
            Module,
            AllModules,
            AllUnnamedModules,
        }

        internal sealed class Definition
        {

            static readonly object present = new();
            readonly object sync = new();
            readonly bool isOpen;
            readonly HashSet<string> packages;
            readonly Dictionary<string, PackageExports> exports = new(StringComparer.Ordinal);
            readonly ConditionalWeakTable<object, object> reads = new();
            bool readsAllUnnamed;

            internal Definition(string name, object module, bool isOpen, HashSet<string> packages)
            {
                Name = name;
                Module = module;
                this.isOpen = isOpen;
                this.packages = packages;
            }

            internal string Name { get; }

            internal object Module { get; }

            internal bool ExportsAllPackages => isOpen;

            internal void AddRead(object target)
            {
                lock (sync)
                {
                    if (target == null)
                        readsAllUnnamed = true;
                    else if (target != Module)
                        reads.GetValue(target, _ => present);
                }
            }

            internal bool CanRead(Definition target, object unnamedTarget)
            {
                if (target == this || target?.Name == JavaBase)
                    return true;

                lock (sync)
                {
                    if (target != null)
                        return reads.TryGetValue(target.Module, out _);

                    return readsAllUnnamed || (unnamedTarget != null && reads.TryGetValue(unnamedTarget, out _));
                }
            }

            internal void AddExport(string package, ExportTarget kind, object target)
            {
                if (!packages.Contains(package))
                    throw new java.lang.IllegalArgumentException($"Package {package} is absent from module {Name}.");

                if (target == Module)
                    return;

                lock (sync)
                {
                    if (!exports.TryGetValue(package, out var entry))
                        exports.Add(package, entry = new PackageExports());

                    switch (kind)
                    {
                        case ExportTarget.AllModules:
                            entry.ToAll = true;
                            break;
                        case ExportTarget.AllUnnamedModules:
                            entry.ToAllUnnamed = true;
                            break;
                        case ExportTarget.Module:
                            entry.ToModules.GetValue(target, _ => present);
                            break;
                    }
                }
            }

            internal bool IsExported(string package, Definition target, object unnamedTarget)
            {
                if (isOpen || target == this)
                    return true;

                var module = target?.Module ?? unnamedTarget;
                lock (sync)
                {
                    return exports.TryGetValue(package, out var entry)
                        && (entry.ToAll || (target == null && entry.ToAllUnnamed)
                            || (module != null && entry.ToModules.TryGetValue(module, out _)));
                }
            }

            sealed class PackageExports
            {
                internal bool ToAll;
                internal bool ToAllUnnamed;
                internal readonly ConditionalWeakTable<object, object> ToModules = new();
            }

        }

    }

#endif

}
