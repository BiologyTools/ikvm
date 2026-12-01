package java.lang;

/**
 * Adapts the OpenJDK 11 byte-array string operations to IKVM's CLR string storage.
 */
final class StringInterop {
    private StringInterop() {
    }

    static String fromBytes(byte[] value, byte coder) {
        return new String(coder == String.LATIN1 ? StringLatin1.toChars(value) : StringUTF16.toChars(value));
    }

    static byte[] value(String value) {
        return StringUTF16.toBytes(value.toCharArray(), 0, value.length());
    }

    static void getBytes(String value, byte[] destination, int offset, byte coder) {
        if (coder != String.UTF16) {
            throw new IllegalArgumentException("Expected a UTF-16 destination");
        }

        for (int index = 0; index < value.length(); index++) {
            StringUTF16.putChar(destination, offset + index, value.charAt(index));
        }
    }

    static void checkIndex(int index, int length) {
        if (index < 0 || index >= length) {
            throw new StringIndexOutOfBoundsException(index);
        }
    }

    static void checkOffset(int offset, int length) {
        if (offset < 0 || offset > length) {
            throw new StringIndexOutOfBoundsException(offset);
        }
    }

    static void checkBoundsOffCount(int offset, int count, int length) {
        if (offset < 0 || count < 0 || offset > length - count) {
            throw new StringIndexOutOfBoundsException();
        }
    }

    static void checkBoundsBeginEnd(int begin, int end, int length) {
        if (begin < 0 || begin > end || end > length) {
            throw new StringIndexOutOfBoundsException();
        }
    }

    static boolean isBlank(String value) {
        for (int index = 0; index < value.length();) {
            int codePoint = value.codePointAt(index);
            if (!Character.isWhitespace(codePoint)) {
                return false;
            }
            index += Character.charCount(codePoint);
        }
        return true;
    }
}
