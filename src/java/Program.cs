using IKVM.Attributes;
using IKVM.Runtime;

// Let Launcher.Run apply command-line properties before the runtime initializes Java.
[module: JavaModule]

namespace IKVM.Tools.Java
{

    public static class Program
    {

        [HideFromJava]
        public static int Main(string[] args) => Launcher.Run(null, null, false, args, "", null);

    }

}
