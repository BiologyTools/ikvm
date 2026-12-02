#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 4 || ( $1 != nio && $1 != zip ) ]]; then
    echo "Usage: $0 nio|zip OUTPUT_DIRECTORY OPENJDK_SOURCE_DIRECTORY BASELINE_NATIVE_DIRECTORY" >&2
    exit 2
fi

case $(uname -s) in
    Linux)
        platform=linux
        extension=so
        defines=(-D_GNU_SOURCE -D_LARGEFILE64_SOURCE)
        link_options=(-shared -Wl,-z,defs '-Wl,-rpath,$ORIGIN')
        ;;
    Darwin)
        platform=darwin
        extension=dylib
        defines=(-D_DARWIN_C_SOURCE -DMACOSX -D_ALLBSD_SOURCE)
        link_options=(-dynamiclib '-Wl,-rpath,@loader_path')
        ;;
    *)
        echo "This build needs Linux or macOS." >&2
        exit 2
        ;;
esac

jdk=$(cd -- "${JAVA_HOME:?Set JAVA_HOME to the matching full OpenJDK 11 JDK}" && pwd -P)
if [[ ! -f $jdk/lib/src.zip || ! -x $jdk/bin/javac || ! -f $jdk/include/$platform/jni_md.h ]]; then
    echo "Use a full OpenJDK 11 JDK for $platform with lib/src.zip and JNI headers." >&2
    exit 2
fi

library=$1
mkdir -p "$2"
output=$(cd -- "$2" && pwd -P)
openjdk=$(cd -- "$3/src" && pwd -P)
baseline=$(cd -- "$4" && pwd -P)
base=$openjdk/java.base
repo=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../../.." && pwd)
work=$(mktemp -d "$output/$library.XXXXXX")
mkdir "$work/source" "$work/headers" "$work/classes"
binary=lib$library.$extension

includes=(-I"$work/headers" -I"$jdk/include" -I"$jdk/include/$platform"
    -I"$base/share/native/libjava" -I"$base/unix/native/libjava")
dependencies=(-liava -ljvm)
if [[ $platform == darwin ]]; then
    link_options+=("-Wl,-install_name,@rpath/$binary")
fi

if [[ $library == nio ]]; then
    classes=(java/lang/{Integer,Long}.java java/nio/MappedByteBuffer.java
        sun/nio/ch/{FileChannelImpl,FileDispatcherImpl,FileKey,IOStatus,IOUtil,NativeThread}.java
        sun/nio/fs/{UnixCopyFile,UnixNativeDispatcher}.java)
    sources=("$base/unix/native/libnio/ch/"{FileChannelImpl,FileDispatcherImpl,FileKey,IOUtil,NativeThread}.c
        "$base/unix/native/libnio/fs/"{UnixCopyFile,UnixNativeDispatcher}.c
        "$base/unix/native/libnio/MappedByteBuffer.c")
    includes+=(-I"$openjdk/hotspot/share/include" -I"$openjdk/hotspot/os/posix/include"
        -I"$base/share/native/libnet" -I"$base/unix/native/libnet"
        -I"$base/share/native/libnio/ch" -I"$base/unix/native/libnio/ch")
    if [[ $platform == darwin ]]; then
        classes+=(sun/nio/fs/{BsdNativeDispatcher,MacOSXNativeDispatcher}.java)
        sources+=("$base/macosx/native/libnio/fs/"{BsdNativeDispatcher,MacOSXNativeDispatcher}.c)
        dependencies+=(-framework CoreFoundation)
    else
        classes+=(sun/nio/fs/LinuxNativeDispatcher.java)
        sources+=("$base/linux/native/libnio/fs/LinuxNativeDispatcher.c")
        dependencies+=(-ldl -pthread)
    fi
else
    legacy=$repo/ext/openjdk/jdk/src
    zip=$base/share/native/libzip
    classes=(java/util/zip/{Inflater,Deflater,Adler32,CRC32}.java)
    sources=("$zip/"{Adler32,CRC32,Inflater,Deflater}.c
        "$legacy/share/native/java/util/zip/zip_util.c" "$zip/zlib/"*.c)
    includes+=(-I"$legacy/share/javavm/export" -I"$legacy/solaris/javavm/export"
        -I"$legacy/share/native/java/io" -I"$legacy/solaris/native/java/io" -I"$zip/zlib")
    defines+=(-DHAVE_UNISTD_H)
    if [[ $platform == linux ]]; then
        defines+=(-DUSE_MMAP)
    fi
fi

cd "$work/source"
module_sources=("${classes[@]/#/java.base/}")
"$jdk/bin/jar" -xf "$jdk/lib/src.zip" "${module_sources[@]}"
"$jdk/bin/javac" --patch-module java.base=java.base -implicit:none -XDignore.symbol.file \
    -h "$work/headers" -d "$work/classes" "${module_sources[@]}"

"${CC:-cc}" -std=c99 -fPIC -g -O1 "${link_options[@]}" "${defines[@]}" "${includes[@]}" \
    "$repo/src/libnio/jni_onload.c" "${sources[@]}" -L"$baseline" "${dependencies[@]}" \
    -o "$work/$binary"
printf '%s\n' "$work/$binary"
