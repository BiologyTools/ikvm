#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 6 ]]; then
    echo "Usage: $0 LAUNCHER_DIRECTORY NATIVE_IMAGE_DIRECTORY OPENJDK_SOURCE_DIRECTORY COMPILER_DLL FRAMEWORK_REF_DIRECTORY WORK_DIRECTORY" >&2
    exit 2
fi

case $(uname -s) in
    Linux) extension=so ;;
    Darwin) extension=dylib ;;
    *) echo "This test needs Linux or macOS." >&2; exit 2 ;;
esac

script_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)
jdk=$(cd -- "${JAVA_HOME:?Set JAVA_HOME to the matching full OpenJDK 11 JDK}" && pwd -P)
launcher=$1
baseline=$2
openjdk_sources=$3
compiler=$4
ref_pack=$5
mkdir -p "$6"
output=$(cd -- "$6" && pwd -P)
work=$(mktemp -d "$output/bootstrap.XXXXXX")
printf 'Smoke test files are in %s\n' "$work"

bin=$work/launcher
image=$work/image
mkdir -p "$bin" "$image" "$work/jmod" "$work/classes"
test -x "$launcher/java"
test -f "$launcher/IKVM.Java.dll"
test -f "$launcher/libikvm.$extension"
cp -a "$launcher/." "$bin/"
cp -a "$baseline/." "$image/"
cp -a "$jdk/conf" "$image/"
for library in nio zip; do
    native=$(bash "$script_dir/Build-UnixNative.sh" "$library" "$work" "$openjdk_sources" "$baseline/bin")
    cp "$native" "$image/bin/lib$library.$extension"
done

"$jdk/bin/jmod" extract --dir "$work/jmod" "$jdk/jmods/java.base.jmod"
mkdir -p "$image/modules/java.base"
cp -a "$work/jmod/classes/." "$image/modules/java.base/"
printf 'ikvm.home=%s\n' "$image" > "$bin/ikvm.properties"

"$jdk/bin/javac" --release 11 -d "$work/classes" "$script_dir/smoke/"{StringIsBlank,BootModuleSmoke}.java
for workload in StringIsBlank BootModuleSmoke; do
    jar=$work/$workload.jar
    exe=$bin/$workload.exe
    "$jdk/bin/jar" --create --file "$jar" --main-class "$workload" -C "$work/classes" "$workload.class"
    expected='String.isBlank OK'
    if [[ $workload == BootModuleSmoke ]]; then
        expected='java.base and String.isBlank OK'
    fi

    printf 'Native launcher %s\n' "$workload"
    result=$("$bin/java" -jar "$jar")
    printf '%s\n' "$result"
    test "$result" = "$expected"

    printf 'ikvmc executable %s\n' "$workload"
    dotnet "$compiler" -target:exe "-out:$exe" "-runtime:$bin/IKVM.Runtime.dll" \
        "-reference:$bin/IKVM.Java.dll" "-lib:$ref_pack" "$jar"
    result=$(dotnet exec --runtimeconfig "$bin/java.runtimeconfig.json" --depsfile "$bin/java.deps.json" "$exe")
    printf '%s\n' "$result"
    test "$result" = "$expected"
done
