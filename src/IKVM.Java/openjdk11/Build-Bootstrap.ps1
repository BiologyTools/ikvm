
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $OutputDirectory,
    [Parameter(Mandatory)] [string] $WindowsJavaBuildDirectory,
    [Parameter(Mandatory)] [string] $CompilerPath,
    [Parameter(Mandatory)] [string] $RuntimeReference,
    [Parameter(Mandatory)] [string] $FrameworkReferenceDirectory,
    [string] $JdkHome = $env:JAVA_HOME
)

$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path "$PSScriptRoot/../../..").Path
$jdk = (Resolve-Path -LiteralPath $JdkHome).Path
if (!(Select-String -LiteralPath (Join-Path $jdk 'release') -Pattern '^JAVA_VERSION="11(?:[.+-]|")' -Quiet)) {
    throw "Expected an OpenJDK 11 home with sources and JMODs at $jdk."
}
$javaBuild = (Resolve-Path -LiteralPath $WindowsJavaBuildDirectory).Path
$compiler = (Resolve-Path -LiteralPath $CompilerPath).Path
$runtime = (Resolve-Path -LiteralPath $RuntimeReference).Path
$framework = (Resolve-Path -LiteralPath $FrameworkReferenceDirectory).Path
$legacyClasses = Join-Path $javaBuild 'classes'
$output = (New-Item -ItemType Directory -Force $OutputDirectory).FullName
$work = (New-Item -ItemType Directory (Join-Path $output ([Guid]::NewGuid().ToString('N')))).FullName
$sources = (New-Item -ItemType Directory "$work/sources").FullName
$overlays = (New-Item -ItemType Directory "$work/classes").FullName

$files = @('java/lang/Class.java', 'java/lang/ClassLoader.java', 'java/security/AccessController.java')
$sourceArchive = [IO.Compression.ZipFile]::OpenRead((Join-Path $jdk 'lib/src.zip'))
try {
    foreach ($file in $files) {
        $entry = $sourceArchive.GetEntry("java.base/$file")
        if ($null -eq $entry) { throw "The JDK source archive does not contain java.base/$file." }
        $target = Join-Path $sources $file
        $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target)
    }
} finally {
    $sourceArchive.Dispose()
}

# Give git apply a directory without a containing checkout so it applies paths relative to the extracted sources.
$previousCeiling = $env:GIT_CEILING_DIRECTORIES
try {
    $env:GIT_CEILING_DIRECTORIES = $work
    git -C $sources apply --no-index "$PSScriptRoot/java.base.patch"
    if ($LASTEXITCODE -ne 0) { throw "OpenJDK source patch failed. Sources are in $sources." }
} finally {
    $env:GIT_CEILING_DIRECTORIES = $previousCeiling
}

foreach ($file in 'ikvm/runtime/Util.class', 'ikvm/lang/Internal.class', 'ikvm/internal/CallerID.class', 'java/lang/ClassSerializationProxy.class') {
    $target = Join-Path $sources $file
    $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
    Copy-Item -LiteralPath (Join-Path $legacyClasses $file) -Destination $target
}

$responseFile = Join-Path $javaBuild 'IKVM.Java.runtime.win.javac.rsp'
$response = Get-Content -LiteralPath $responseFile
$bootClasspath = [Array]::IndexOf($response, '-bootclasspath')
if ($bootClasspath -lt 0 -or $bootClasspath + 1 -ge $response.Count) {
    throw "The javac response file does not specify a boot class path: $responseFile."
}
$requiredStubs = @('IKVM.Runtime.jar', 'System.Runtime.jar', 'System.Diagnostics.StackTrace.jar')
$stubs = @($response[$bootClasspath + 1].Trim('"').Split([IO.Path]::PathSeparator) |
    Where-Object { (Split-Path $_ -Leaf) -in $requiredStubs })
if ($stubs.Count -ne $requiredStubs.Count) { throw "The javac response file does not identify the required stub JARs." }
foreach ($stub in $stubs) { $null = Get-Item -LiteralPath $stub }

$modulePath = (@($sources) + $stubs) -join [IO.Path]::PathSeparator
$javaFiles = @($files | ForEach-Object { Join-Path $sources $_ })
& "$jdk/bin/javac.exe" --patch-module "java.base=$modulePath" -implicit:none '-XDignore.symbol.file' -d $overlays @javaFiles
if ($LASTEXITCODE -ne 0) { throw "The OpenJDK class patches did not compile. Sources are in $sources." }

$helperJar = Join-Path $work 'ikvm-support.jar'
& "$jdk/bin/jar.exe" --create --file $helperJar -C $legacyClasses ikvm
if ($LASTEXITCODE -ne 0) { throw "Could not package existing IKVM helper classes into $helperJar." }

[xml]$map = Get-Content -LiteralPath "$repository/src/IKVM.Java/map.xml" -Raw
$namespaces = [Xml.XmlNamespaceManager]::new($map.NameTable)
$namespaces.AddNamespace('m', $map.DocumentElement.NamespaceURI)
$constructor = $map.SelectSingleNode("//m:class[@name='java.lang.String']/m:clinit/m:body/m:newobj", $namespaces)
if ($constructor.PreviousSibling.LocalName -ne 'ldnull') { throw 'The case-insensitive comparator remap has changed.' }
$null = $constructor.ParentNode.RemoveChild($constructor.PreviousSibling)
$constructor.SetAttribute('sig', '()V')
$remap = Join-Path $work 'map.xml'
$map.Save($remap)

$helpers = @(Get-ChildItem "$legacyClasses/java/lang" -Filter '*.class' |
    Where-Object Name -Match '^(Thread|StringHelper|ThrowableHelper|LangHelper|ClassSerializationProxy)(\$.*)?\.class$' |
    ForEach-Object FullName)
$patchedClasses = @(Get-ChildItem $overlays -Recurse -Filter '*.class' | ForEach-Object FullName)
$references = @(Get-ChildItem $framework -Filter '*.dll' | ForEach-Object { "-reference:$($_.FullName)" })
$version = [Reflection.AssemblyName]::GetAssemblyName($runtime).Version
$javaAssembly = Join-Path $work 'IKVM.Java.dll'
# Match the normal class library build's final-field ABI for managed runtime callers.
$options = @('-bootstrap', '-nostdlib', '-strictfinalfieldsemantics', '-target:library', '-assembly:IKVM.Java', "-version:$version",
    "-out:$javaAssembly", "-keyfile:$repository/ikvm.snk", "-runtime:$runtime", "-reference:$runtime",
    "-assemblyattributes:$legacyClasses/__AssemblyInfo.class", "-lib:$framework", "-remap:$remap")
& $compiler @options @references $helperJar @helpers @patchedClasses "$jdk/jmods/java.base.jmod" *> "$work/ikvmc.log"
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $javaAssembly -PathType Leaf)) {
    throw "The bootstrap import did not produce an assembly. See $work/ikvmc.log."
}

Get-Item -LiteralPath $javaAssembly
