
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $OutputDirectory,
    [Parameter(Mandatory)] [Alias('WindowsJavaBuildDirectory')] [string] $JavaBuildDirectory,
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
$javaBuild = (Resolve-Path -LiteralPath $JavaBuildDirectory).Path
$compiler = (Resolve-Path -LiteralPath $CompilerPath).Path
$runtime = (Resolve-Path -LiteralPath $RuntimeReference).Path
$framework = (Resolve-Path -LiteralPath $FrameworkReferenceDirectory).Path
$exeSuffix = if ([IO.Path]::DirectorySeparatorChar -eq '\') { '.exe' } else { '' }
$javac = Join-Path $jdk "bin/javac$exeSuffix"
$jar = Join-Path $jdk "bin/jar$exeSuffix"
$legacyClasses = Join-Path $javaBuild 'classes'
$output = (New-Item -ItemType Directory -Force $OutputDirectory).FullName
$work = (New-Item -ItemType Directory (Join-Path $output ([Guid]::NewGuid().ToString('N')))).FullName
$sources = (New-Item -ItemType Directory "$work/sources").FullName
$overlays = (New-Item -ItemType Directory "$work/classes").FullName
$threadSources = (New-Item -ItemType Directory "$work/thread-source").FullName
$threadClasses = (New-Item -ItemType Directory "$work/thread-classes").FullName
$threadSource = [IO.File]::ReadAllText("$repository/src/IKVM.Java/local/java/lang/Thread.java")
[IO.File]::WriteAllText("$threadSources/Thread.java", $threadSource.Replace("`r`n", "`n"))

$files = @('java/lang/Class.java', 'java/lang/ClassLoader.java', 'java/lang/System.java', 'java/lang/reflect/Method.java', 'java/io/FileDescriptor.java',
    'java/security/AccessController.java', 'java/security/ProtectionDomain.java', 'jdk/internal/loader/BootLoader.java', 'jdk/internal/misc/Signal.java')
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
    git -C $threadSources apply --no-index "$PSScriptRoot/Thread.patch"
    if ($LASTEXITCODE -ne 0) { throw "IKVM Thread source patch failed. Sources are in $threadSources." }
} finally {
    $env:GIT_CEILING_DIRECTORIES = $previousCeiling
}

$helperClasses = @('ikvm/runtime/Util.class', 'ikvm/runtime/AssemblyClassLoader.class', 'ikvm/lang/Internal.class',
    'ikvm/lang/Property.class', 'ikvm/internal/CallerID.class', 'java/lang/ClassSerializationProxy.class')
foreach ($file in $helperClasses) {
    $target = Join-Path $sources $file
    $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
    Copy-Item -LiteralPath (Join-Path $legacyClasses $file) -Destination $target
}

$responseFiles = @(Get-ChildItem -LiteralPath $javaBuild -File -Filter 'IKVM.Java.runtime.*.javac.rsp')
if ($responseFiles.Count -ne 1) {
    throw "Expected one IKVM.Java.runtime.*.javac.rsp in $javaBuild. Pass a platform-specific baseline Java build directory."
}
$responseFile = $responseFiles[0].FullName
$response = Get-Content -LiteralPath $responseFile
$bootClasspath = [Array]::IndexOf($response, '-bootclasspath')
if ($bootClasspath -lt 0 -or $bootClasspath + 1 -ge $response.Count) {
    throw "The javac response file does not specify a boot class path: $responseFile."
}
$requiredStubs = @('IKVM.Runtime.jar', 'System.Runtime.jar', 'System.Diagnostics.StackTrace.jar')
$legacyBootClasspath = $response[$bootClasspath + 1].Trim('"')
$stubs = @($legacyBootClasspath.Split([IO.Path]::PathSeparator) |
    Where-Object { (Split-Path $_ -Leaf) -in $requiredStubs })
if ($stubs.Count -ne $requiredStubs.Count) { throw "The javac response file does not identify the required stub JARs." }
foreach ($stub in $stubs) { $null = Get-Item -LiteralPath $stub }

$modulePath = (@($sources) + $stubs) -join [IO.Path]::PathSeparator
$stringInterop = Join-Path $sources 'java/lang/StringInterop.java'
Copy-Item -LiteralPath "$PSScriptRoot/java/lang/StringInterop.java" -Destination $stringInterop
$javaFiles = @($files | ForEach-Object { Join-Path $sources $_ }) + $stringInterop
& $javac --patch-module "java.base=$modulePath" -implicit:none '-XDignore.symbol.file' -d $overlays @javaFiles
if ($LASTEXITCODE -ne 0) { throw "The OpenJDK class patches did not compile. Sources are in $sources." }

# IKVM's managed Thread implementation still uses the Java 8 class and stub APIs.
$threadBootClasspath = ($legacyClasses, $legacyBootClasspath -join [IO.Path]::PathSeparator).Replace('\', '/')
$threadResponse = Join-Path $work 'thread.javac.rsp'
$threadArgs = @('-source', '8', '-target', '8', '-encoding', 'UTF-8', '-parameters', '-implicit:none', '-nowarn',
    '-bootclasspath', ('"{0}"' -f $threadBootClasspath), '-d', ('"{0}"' -f $threadClasses.Replace('\', '/')),
    ('"{0}/Thread.java"' -f $threadSources.Replace('\', '/')))
[IO.File]::WriteAllLines($threadResponse, [string[]]$threadArgs)
& $javac "@$threadResponse"
if ($LASTEXITCODE -ne 0) { throw "The IKVM Thread source patch did not compile. Sources are in $threadSources." }

$helperJar = Join-Path $work 'ikvm-support.jar'
& $jar --create --file $helperJar -C $legacyClasses ikvm
if ($LASTEXITCODE -ne 0) { throw "Could not package existing IKVM helper classes into $helperJar." }

[xml]$map = Get-Content -LiteralPath "$repository/src/IKVM.Java/map.xml" -Raw
$namespaces = [Xml.XmlNamespaceManager]::new($map.NameTable)
$namespaces.AddNamespace('m', $map.DocumentElement.NamespaceURI)
$stringClass = $map.SelectSingleNode("//m:class[@name='java.lang.String']", $namespaces)
$constructor = $stringClass.SelectSingleNode('m:clinit/m:body/m:newobj', $namespaces)
if ($constructor.PreviousSibling.LocalName -ne 'ldnull') { throw 'The case-insensitive comparator remap has changed.' }
$null = $constructor.ParentNode.RemoveChild($constructor.PreviousSibling)
$constructor.SetAttribute('sig', '()V')
[xml]$stringRemap = Get-Content -LiteralPath "$PSScriptRoot/String.remap.xml" -Raw
foreach ($member in $stringRemap.DocumentElement.ChildNodes) {
    $null = $stringClass.AppendChild($map.ImportNode($member, $true))
}
$byteConstructors = @('([B)V', '([BII)V', '([BLjava.lang.String;)V', '([BIILjava.lang.String;)V',
    '([BLjava.nio.charset.Charset;)V', '([BIILjava.nio.charset.Charset;)V')
foreach ($signature in $byteConstructors) {
    $redirect = $stringClass.SelectSingleNode("m:constructor[@sig='$signature']/m:redirect", $namespaces)
    $redirect.SetAttribute('class', 'java.lang.StringInterop')
    $redirect.SetAttribute('name', 'decode')
}
foreach ($signature in '()[B', '(Ljava.lang.String;)[B', '(Ljava.nio.charset.Charset;)[B') {
    $redirect = $stringClass.SelectSingleNode("m:method[@name='getBytes' and @sig='$signature']/m:redirect", $namespaces)
    $redirect.SetAttribute('class', 'java.lang.StringInterop')
}
$lambdaCompiler = $map.SelectSingleNode("//m:class[@name='java.lang.invoke.LambdaForm']/m:method[@name='compileToBytecode']", $namespaces)
$lambdaCompiler.SetAttribute('sig', '()V')
$lambdaGeneratorCall = $lambdaCompiler.SelectSingleNode('m:replace-method-call/m:code/m:call', $namespaces)
$lambdaNameReceiver = $map.CreateElement('ldarg_0', $map.DocumentElement.NamespaceURI)
$lambdaNameCall = $map.CreateElement('call', $map.DocumentElement.NamespaceURI)
$lambdaNameCall.SetAttribute('class', 'java.lang.invoke.LambdaForm')
$lambdaNameCall.SetAttribute('name', 'lambdaName')
$lambdaNameCall.SetAttribute('sig', '()Ljava.lang.String;')
$null = $lambdaGeneratorCall.ParentNode.InsertBefore($lambdaNameReceiver, $lambdaGeneratorCall)
$null = $lambdaGeneratorCall.ParentNode.InsertBefore($lambdaNameCall, $lambdaGeneratorCall)
$lambdaGeneratorCall.SetAttribute('sig', '(Ljava.lang.invoke.LambdaForm;Ljava.lang.invoke.MethodType;Ljava.lang.String;)Ljava.lang.invoke.MemberName;')
$pairwiseConversion = $map.SelectSingleNode("//m:class[@name='java.lang.invoke.MethodHandleImpl']/m:method[@name='makePairwiseConvert']", $namespaces)
$null = $pairwiseConversion.ParentNode.RemoveChild($pairwiseConversion)
$remap = Join-Path $work 'map.xml'
$map.Save($remap)

$helpers = @(Get-ChildItem "$legacyClasses/java/lang" -Filter '*.class' |
    Where-Object Name -Match '^(StringHelper|ThrowableHelper|LangHelper|ClassSerializationProxy)(\$.*)?\.class$' |
    ForEach-Object FullName)
$patchedClasses = @(Get-ChildItem $overlays -Recurse -Filter '*.class' | ForEach-Object FullName)
$patchedThread = @(Get-ChildItem $threadClasses -Recurse -Filter '*.class' | ForEach-Object FullName)
$references = @(Get-ChildItem $framework -Filter '*.dll' | ForEach-Object { "-reference:$($_.FullName)" })
$version = [Reflection.AssemblyName]::GetAssemblyName($runtime).Version
$javaAssembly = Join-Path $work 'IKVM.Java.dll'
# Match the normal class library build's final-field ABI for managed runtime callers.
$options = @('-bootstrap', '-nostdlib', '-strictfinalfieldsemantics', '-target:library', '-assembly:IKVM.Java', "-version:$version",
    "-out:$javaAssembly", "-keyfile:$repository/ikvm.snk", "-runtime:$runtime", "-reference:$runtime",
    "-assemblyattributes:$legacyClasses/__AssemblyInfo.class", "-lib:$framework", "-remap:$remap")
$compilerArgs = $options + $references + @($helperJar) + $helpers + $patchedClasses + $patchedThread + @("$jdk/jmods/java.base.jmod")
if ([IO.Path]::GetExtension($compiler) -eq '.dll') {
    dotnet $compiler @compilerArgs *> "$work/ikvmc.log"
} else {
    & $compiler @compilerArgs *> "$work/ikvmc.log"
}
if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $javaAssembly -PathType Leaf)) {
    throw "The bootstrap import did not produce an assembly. See $work/ikvmc.log."
}

Get-Item -LiteralPath $javaAssembly
