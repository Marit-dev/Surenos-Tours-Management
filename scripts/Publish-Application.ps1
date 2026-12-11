param([string]$OutputPath = '.local/publish', [switch]$IncludeMigrationBundle, [switch]$SelfContained)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
Push-Location $repoRoot
try {
    $destination = [IO.Path]::GetFullPath($OutputPath, $repoRoot)
    if (Test-Path -LiteralPath $destination) { throw 'El destino debe ser nuevo. Publica cada versión en una carpeta distinta.' }
    # Build in isolation: Windows dev servers can hold native modules in frontend/node_modules.
    $buildRoot=Join-Path $repoRoot ('.local/publish-build-'+[guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $buildRoot -Force | Out-Null
    foreach($entry in @('src','public','package.json','package-lock.json','index.html','vite.config.ts','tsconfig.json','tsconfig.app.json','tsconfig.node.json')) {
        $source=Join-Path (Join-Path $repoRoot 'frontend') $entry
        if(Test-Path -LiteralPath $source) { Copy-Item -LiteralPath $source -Destination $buildRoot -Recurse }
    }
    $env:VITE_API_BASE_URL='/api'
    npm --prefix $buildRoot ci
    if ($LASTEXITCODE -ne 0) { throw 'Falló npm ci.' }
    npm --prefix $buildRoot run build
    if ($LASTEXITCODE -ne 0) { throw 'Falló el build frontend.' }
    $publishArgs=@('publish','backend/src/SurenosTours.Api','--configuration','Release','--output',$destination)
    if($SelfContained) { $publishArgs+=@('--runtime','win-x64','--self-contained','true','-p:RuntimeFrameworkVersion=10.0.16') }
    dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) { throw 'Falló dotnet publish.' }
    New-Item -ItemType Directory -Path (Join-Path $destination 'wwwroot') -Force | Out-Null
    Copy-Item -Path (Join-Path $buildRoot 'dist/*') -Destination (Join-Path $destination 'wwwroot') -Recurse
    if ($IncludeMigrationBundle) {
        dotnet tool restore
        if ($LASTEXITCODE -ne 0) { throw 'Falló la restauración de dotnet-ef.' }
        dotnet ef migrations bundle --configuration Release --project backend/src/SurenosTours.Infrastructure --startup-project backend/src/SurenosTours.Api --output (Join-Path $destination 'efbundle.exe')
        if ($LASTEXITCODE -ne 0) { throw 'Falló el bundle de migraciones.' }
    }
    Write-Output "Publicación preparada en $destination. Sin credenciales ni aplicación de migraciones."
} finally { Pop-Location }
