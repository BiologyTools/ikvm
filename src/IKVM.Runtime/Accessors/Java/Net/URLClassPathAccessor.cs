using System;

namespace IKVM.Runtime.Accessors.Java.Net
{

#if !FIRST_PASS && !IMPORTER && !EXPORTER

    /// <summary>
    /// Provides runtime access to the URL class path implementation in the active Java library.
    /// </summary>
    internal sealed class URLClassPathAccessor : Accessor<object>
    {

        const string java8TypeName = "sun.misc.URLClassPath";
        const string java11TypeName = "jdk.internal.loader.URLClassPath";

        MethodAccessor<Func<global::java.net.URL[], object>> java8Constructor;
        MethodAccessor<Func<global::java.net.URL[], global::java.security.AccessControlContext, object>> java11Constructor;
        MethodAccessor<Func<object, string, bool, global::java.util.Enumeration>> findResources;

        public URLClassPathAccessor(AccessorTypeResolver resolver) :
            base(resolver, resolver(java11TypeName) != null ? java11TypeName : java8TypeName)
        {
        }

        public object Init(global::java.net.URL[] urls) => Type.FullName == java11TypeName
            ? GetConstructor(ref java11Constructor, typeof(global::java.net.URL[]), typeof(global::java.security.AccessControlContext)).Invoker(urls, null)
            : GetConstructor(ref java8Constructor, typeof(global::java.net.URL[])).Invoker(urls);

        public global::java.util.Enumeration InvokeFindResources(object self, string name, bool check) =>
            GetMethod(ref findResources, nameof(findResources), typeof(global::java.util.Enumeration), typeof(string), typeof(bool)).Invoker(self, name, check);

    }

#endif

}
