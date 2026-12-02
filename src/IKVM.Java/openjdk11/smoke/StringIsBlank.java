public final class StringIsBlank {
    public static void main(String[] args) {
        if (!"".isBlank() || !"\t\u2003".isBlank() || "x".isBlank() || "\u00a0".isBlank()) {
            throw new AssertionError("String.isBlank returned an unexpected result");
        }
        System.out.println("String.isBlank OK");
    }
}
