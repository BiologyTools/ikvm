using System;

namespace IKVM.Runtime.Accessors.Java.Lang
{

#if !FIRST_PASS && !IMPORTER && !EXPORTER

    internal sealed class ConstantPoolAccessor : Accessor<object>
    {

        MethodAccessor<Func<object>> constructor;
        FieldAccessor<object, object> constantPoolOop;

        public ConstantPoolAccessor(AccessorTypeResolver resolver) : base(resolver, "jdk.internal.reflect.ConstantPool")
        {

        }

        public object Create(object[] entries)
        {
            var pool = GetConstructor(ref constructor).Invoker();
            GetField(ref constantPoolOop, nameof(constantPoolOop)).SetValue(pool, entries);
            return pool;
        }

    }

#endif

}
