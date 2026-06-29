$ErrorActionPreference = "Stop"

$projectPath = "Nixirtrace\Nixirtrace.csproj"
$publishDir = "Nixirtrace\bin\Release\net10.0-windows\win-x64\publish"

Write-Host "Publishing the application..."
dotnet publish $projectPath -c Release -r win-x64 --self-contained false -p:PublishReadyToRun=false -p:TieredCompilation=false

if ($LASTEXITCODE -ne 0) {
    Write-Error "Publish failed"
    exit 1
}

Write-Host "Building the installer with Inno Setup..."
$innoCompiler = "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"

if (-Not (Test-Path $innoCompiler)) {
    Write-Error "Inno Setup compiler not found at $innoCompiler"
    exit 1
}

& $innoCompiler "installer.iss"

if ($LASTEXITCODE -ne 0) {
    Write-Error "Inno Setup build failed"
    exit 1
}

Write-Host "Installer build complete. Check the Output folder."
