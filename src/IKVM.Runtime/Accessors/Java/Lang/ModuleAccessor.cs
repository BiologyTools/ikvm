namespace IKVM.Runtime.Accessors.Java.Lang
{

#if !FIRST_PASS && !IMPORTER && !EXPORTER

    internal sealed class ModuleAccessor : Accessor<object>
    {

        FieldAccessor<object, string> name;
        FieldAccessor<object, object> loader;

        public ModuleAccessor(AccessorTypeResolver resolver) : base(resolver, "java.lang.Module")
        {

        }

        public string GetName(object module) => GetField(ref name, nameof(name)).GetValue(module);

        public java.lang.ClassLoader GetLoader(object module) =>
            (java.lang.ClassLoader)GetField(ref loader, nameof(loader)).GetValue(module);

    }

#endif

}
