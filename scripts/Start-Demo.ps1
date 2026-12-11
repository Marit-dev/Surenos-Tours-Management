param([Parameter(Mandatory)][string]$PublishPath)
$ErrorActionPreference='Stop'
$repoRoot=Split-Path $PSScriptRoot -Parent
$meta=Get-Content -LiteralPath (Join-Path $repoRoot '.local/demo/environment.json') -Raw | ConvertFrom-Json
if ($meta.database -notmatch '^SurenosTours_Demo_[0-9a-f]{32}$' -or $meta.origin -ne 'https://localhost:7443') { throw 'Metadata de demostración inválida.' }
$publish=[IO.Path]::GetFullPath($PublishPath,$repoRoot)
if (!(Test-Path -LiteralPath (Join-Path $publish 'wwwroot/index.html'))) { throw 'Publicación SPA incompleta.' }
$connection=New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$connection['Data Source']=$meta.server; $connection['Initial Catalog']=$meta.database; $connection['Integrated Security']=$true; $connection['Encrypt']=$true; $connection['TrustServerCertificate']=$true
$env:ASPNETCORE_ENVIRONMENT='Production'
$env:ASPNETCORE_URLS=$meta.origin
$env:ConnectionStrings__DefaultConnection=$connection.ConnectionString
$env:Demo__Enabled='true'; $env:Demo__DatabaseName=$meta.database; $env:Demo__InstanceId=$meta.instance
$env:DataProtection__KeysPath=Join-Path $repoRoot '.local/demo/keys'
if(Test-Path -LiteralPath (Join-Path $publish 'SurenosTours.Api.exe')) { & (Join-Path $publish 'SurenosTours.Api.exe') --contentRoot $publish }
else { dotnet (Join-Path $publish 'SurenosTours.Api.dll') --contentRoot $publish }
