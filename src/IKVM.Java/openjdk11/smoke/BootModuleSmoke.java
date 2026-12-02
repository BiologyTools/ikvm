public final class BootModuleSmoke {
    public static void main(String[] args) {
        Module base = ModuleLayer.boot().findModule("java.base").orElseThrow();
        if (base != String.class.getModule() || base != int[][].class.getModule()
                || base.getClassLoader() != null || BootModuleSmoke.class.getModule().isNamed()) {
            throw new AssertionError("Unexpected bootstrap module identity");
        }
        if (!"\t\u2003".isBlank() || "\u00a0".isBlank()) {
            throw new AssertionError("Unexpected whitespace result");
        }
        System.out.println("java.base and String.isBlank OK");
    }
}
