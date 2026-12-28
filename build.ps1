# Windows x64, .NET SDK and .NET Framework 4.8 targeting pack
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$tools = 'Monitor','Memory','Dock','Space','Audio','Cleaner','Launcher','Connect','ApiStudio'
foreach ($tool in $tools) {
    foreach ($test in 'false','true') {
        $dest = Join-Path $PSScriptRoot "bin/$tool/$test"
        dotnet build Flexy.csproj -c Release --no-incremental "-p:ToolName=$tool" "-p:RunChecks=$test" -o $dest
        if ($LASTEXITCODE -ne 0) { throw "Build failed for $tool" }
        if ($test -eq 'true') {
            & (Join-Path $dest "Check$tool.exe")
            if ($LASTEXITCODE -ne 0) { throw "Failed checks for $tool" }
        } else {
            Copy-Item "docs/$tool.txt","NOTICE.txt" -Destination $dest
            if ($tool -eq 'Audio') { Copy-Item 'NAudio-LICENSE.txt' -Destination $dest }
            Compress-Archive -Path "$dest/*" -DestinationPath "bin/Flexy$tool.zip" -Force
        }
    }
}
