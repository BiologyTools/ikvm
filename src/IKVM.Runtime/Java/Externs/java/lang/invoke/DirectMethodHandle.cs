/*
  Copyright (C) 2011-2015 Jeroen Frijters

  This software is provided 'as-is', without any express or implied
  warranty.  In no event will the authors be held liable for any damages
  arising from the use of this software.

  Permission is granted to anyone to use this software for any purpose,
  including commercial applications, and to alter it and redistribute it
  freely, subject to the following restrictions:

  1. The origin of this software must not be misrepresented; you must not
     claim that you wrote the original software. If you use this software
     in a product, an acknowledgment in the product documentation would be
     appreciated but is not required.
  2. Altered source versions must be plainly marked as such, and must not be
     misrepresented as being the original software.
  3. This notice may not be removed or altered from any source distribution.

  Jeroen Frijters
  jeroen@frijters.net
  
*/
using System;

using IKVM.Runtime;
using IKVM.Runtime.Accessors;

using DirectHandle = java.lang.invoke.DirectMethodHandle;
using LambdaForm = java.lang.invoke.LambdaForm;
using MemberName = java.lang.invoke.MemberName;
using MethodType = java.lang.invoke.MethodType;

namespace IKVM.Java.Externs.java.lang.invoke
{

    static class DirectMethodHandle
	{

#if !FIRST_PASS
        static MethodAccessor<Func<MethodType, LambdaForm, MemberName, DirectHandle>> constructor;
#endif

		// this is called from DirectMethodHandle.makeAllocator() via a map.xml prologue patch
		public static global::java.lang.invoke.DirectMethodHandle makeStringAllocator(global::java.lang.invoke.MemberName member)
		{
#if FIRST_PASS
			throw new NotImplementedException();
#else
			// we cannot construct strings via the standard two-pass approach (allocateObject followed by constructor invocation),
			// so we special case string construction here (to call our static factory method instead)
			if (member.getDeclaringClass() == JVM.Context.JavaBase.TypeOfJavaLangString.ClassObject)
			{
                var type = member.getMethodType().changeReturnType(JVM.Context.JavaBase.TypeOfJavaLangString.ClassObject);
                var form = DirectHandle._preparedLambdaForm(type, global::java.lang.invoke.MethodTypeForm.LF_INVSTATIC);
                // Both libraries have this constructor, but their compiler-generated accessors differ.
                return MethodAccessor<Func<MethodType, LambdaForm, MemberName, DirectHandle>>.LazyGet(
                    ref constructor, typeof(DirectHandle), ".ctor", typeof(void), typeof(MethodType), typeof(LambdaForm), typeof(MemberName))
                    .Invoker(type, form, member);
			}

			return null;
#endif
		}

	}

}
