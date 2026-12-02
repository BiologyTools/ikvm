#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 4 || ( $1 != nio && $1 != zip ) ]]; then
    echo "Usage: $0 nio|zip OUTPUT_DIRECTORY OPENJDK_SOURCE_DIRECTORY BASELINE_NATIVE_DIRECTORY" >&2
    exit 2
fi

jdk=$(realpath "${JAVA_HOME:?Set JAVA_HOME to the matching full OpenJDK 11 JDK}")
if [[ $(uname -s) != Linux || ! -f $jdk/lib/src.zip || ! -x $jdk/bin/javac ]]; then
    echo "This build needs Linux and a full OpenJDK 11 JDK with lib/src.zip." >&2
    exit 2
fi

library=$1
mkdir -p "$2"
output=$(realpath "$2")
openjdk=$(realpath "$3")/src
baseline=$(realpath "$4")
base=$openjdk/java.base
repo=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../../.." && pwd)
work=$(mktemp -d "$output/$library.XXXXXX")
mkdir "$work/source" "$work/headers" "$work/classes"

defines=(-D_GNU_SOURCE -D_LARGEFILE64_SOURCE)
includes=(-I"$work/headers" -I"$jdk/include" -I"$jdk/include/linux"
    -I"$base/share/native/libjava" -I"$base/unix/native/libjava")
dependencies=(-liava -ljvm)
if [[ $library == nio ]]; then
    classes=(java/lang/{Integer,Long}.java java/nio/MappedByteBuffer.java
        sun/nio/ch/{FileChannelImpl,FileDispatcherImpl,FileKey,IOStatus,IOUtil,NativeThread}.java
        sun/nio/fs/{LinuxNativeDispatcher,UnixCopyFile,UnixNativeDispatcher}.java)
    sources=("$base/unix/native/libnio/ch/"{FileChannelImpl,FileDispatcherImpl,FileKey,IOUtil,NativeThread}.c
        "$base/unix/native/libnio/fs/"{UnixCopyFile,UnixNativeDispatcher}.c
        "$base/unix/native/libnio/MappedByteBuffer.c"
        "$base/linux/native/libnio/fs/LinuxNativeDispatcher.c")
    includes+=(-I"$openjdk/hotspot/share/include" -I"$openjdk/hotspot/os/posix/include"
        -I"$base/share/native/libnet" -I"$base/unix/native/libnet"
        -I"$base/share/native/libnio/ch" -I"$base/unix/native/libnio/ch")
    dependencies+=(-ldl -pthread)
else
    legacy=$repo/ext/openjdk/jdk/src
    zip=$base/share/native/libzip
    classes=(java/util/zip/{Inflater,Deflater,Adler32,CRC32}.java)
    sources=("$zip/"{Adler32,CRC32,Inflater,Deflater}.c
        "$legacy/share/native/java/util/zip/zip_util.c" "$zip/zlib/"*.c)
    includes+=(-I"$legacy/share/javavm/export" -I"$legacy/solaris/javavm/export"
        -I"$legacy/share/native/java/io" -I"$legacy/solaris/native/java/io" -I"$zip/zlib")
    defines+=(-DUSE_MMAP -DHAVE_UNISTD_H)
fi

cd "$work/source"
module_sources=("${classes[@]/#/java.base/}")
"$jdk/bin/jar" -xf "$jdk/lib/src.zip" "${module_sources[@]}"
"$jdk/bin/javac" --patch-module java.base=java.base -implicit:none -XDignore.symbol.file \
    -h "$work/headers" -d "$work/classes" "${module_sources[@]}"

"${CC:-cc}" -std=c99 -fPIC -g -O1 -shared "${defines[@]}" "${includes[@]}" \
    "$repo/src/libnio/jni_onload.c" "${sources[@]}" -L"$baseline" "${dependencies[@]}" \
    -Wl,-z,defs '-Wl,-rpath,$ORIGIN' -o "$work/lib$library.so"
printf '%s\n' "$work/lib$library.so"
