package java.lang;

import java.io.UnsupportedEncodingException;
import java.nio.charset.Charset;
import java.util.Objects;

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

    static String decode(byte[] bytes) {
        return decode(bytes, 0, bytes.length);
    }

    static String decode(byte[] bytes, int offset, int length) {
        checkBoundsOffCount(offset, length, bytes.length);
        StringCoding.Result result = StringCoding.decode(bytes, offset, length);
        return fromBytes(result.value, result.coder);
    }

    static String decode(byte[] bytes, String charsetName) throws UnsupportedEncodingException {
        return decode(bytes, 0, bytes.length, charsetName);
    }

    static String decode(byte[] bytes, int offset, int length, String charsetName) throws UnsupportedEncodingException {
        Objects.requireNonNull(charsetName);
        checkBoundsOffCount(offset, length, bytes.length);
        StringCoding.Result result = StringCoding.decode(charsetName, bytes, offset, length);
        return fromBytes(result.value, result.coder);
    }

    static String decode(byte[] bytes, Charset charset) {
        return decode(bytes, 0, bytes.length, charset);
    }

    static String decode(byte[] bytes, int offset, int length, Charset charset) {
        Objects.requireNonNull(charset);
        checkBoundsOffCount(offset, length, bytes.length);
        StringCoding.Result result = StringCoding.decode(charset, bytes, offset, length);
        return fromBytes(result.value, result.coder);
    }

    static byte[] getBytes(String text) {
        return StringCoding.encode(String.UTF16, value(text));
    }

    static byte[] getBytes(String text, String charsetName) throws UnsupportedEncodingException {
        return StringCoding.encode(Objects.requireNonNull(charsetName), String.UTF16, value(text));
    }

    static byte[] getBytes(String text, Charset charset) {
        return StringCoding.encode(Objects.requireNonNull(charset), String.UTF16, value(text));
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
