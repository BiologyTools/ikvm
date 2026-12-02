[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $OutputDirectory,
    [Parameter(Mandatory)] [string] $OpenJdkSourceDirectory,
    [ValidateSet('Nio', 'Zip')] [string] $Library = 'Nio',
    [string] $JdkHome = $env:JAVA_HOME,
    [string] $Configuration = 'Debug',
    [string] $MSBuildPath
)

$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path "$PSScriptRoot/../../..").Path
$jdk = (Resolve-Path -LiteralPath $JdkHome).Path
$openJdk = (Resolve-Path -LiteralPath $OpenJdkSourceDirectory).Path
if (!(Select-String -LiteralPath (Join-Path $jdk 'release') -Pattern '^JAVA_VERSION="11(?:[.+-]|")' -Quiet)) {
    throw "Expected an OpenJDK 11 home with sources at $jdk."
}

$output = (New-Item -ItemType Directory -Force $OutputDirectory).FullName
$work = (New-Item -ItemType Directory (Join-Path $output ([Guid]::NewGuid().ToString('N')))).FullName
$sourceRoot = (New-Item -ItemType Directory "$work/source").FullName
$headers = (New-Item -ItemType Directory "$work/headers").FullName
$classes = (New-Item -ItemType Directory "$work/classes").FullName
$sourcePaths = switch ($Library) {
    'Nio' {
        'sun/nio/fs/WindowsNativeDispatcher.java'
        'sun/nio/ch/FileChannelImpl.java'
        'sun/nio/ch/FileDispatcherImpl.java'
        'sun/nio/ch/FileKey.java'
        'sun/nio/ch/IOUtil.java'
    }
    'Zip' {
        'java/util/zip/Inflater.java'
        'java/util/zip/Deflater.java'
        'java/util/zip/Adler32.java'
        'java/util/zip/CRC32.java'
    }
}

$archive = [IO.Compression.ZipFile]::OpenRead((Join-Path $jdk 'lib/src.zip'))
try {
    $sources = foreach ($sourcePath in $sourcePaths) {
        $entry = $archive.GetEntry("java.base/$sourcePath")
        if ($null -eq $entry) { throw "The JDK source archive does not contain $sourcePath." }
        $source = Join-Path $sourceRoot $sourcePath
        $null = New-Item -ItemType Directory -Force (Split-Path -Parent $source)
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $source)
        $source
    }
} finally {
    $archive.Dispose()
}

& "$jdk/bin/javac.exe" --patch-module "java.base=$sourceRoot" -implicit:none '-XDignore.symbol.file' -h $headers -d $classes @sources
if ($LASTEXITCODE -ne 0) { throw "Could not generate the OpenJDK 11 $Library headers in $headers." }

$target = $Library.ToLowerInvariant()
$buildOptions = @("$repository/src/lib$target/lib$target.clangproj", '-nologo', '-p:TargetIdentifier=win-x64',
    "-p:Configuration=$Configuration", '-p:BuildProjectReferences=false',
    "-p:OpenJdk11SourceDirectory=$openJdk", "-p:OpenJdk11Windows${Library}BuildDirectory=$work")
if ($MSBuildPath) {
    & $MSBuildPath @buildOptions *> "$work/msbuild.log"
} else {
    dotnet msbuild @buildOptions *> "$work/msbuild.log"
}
if ($LASTEXITCODE -ne 0) { throw "Could not build the experimental $target.dll. See $work/msbuild.log." }

Get-Item -LiteralPath "$work/bin/$target.dll"
