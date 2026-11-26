$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$testDirectory = Join-Path ([System.IO.Path]::GetTempPath()) ('stockout-tests-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testDirectory | Out-Null
$testExecutable = Join-Path $testDirectory 'StockOutRegression.exe'
# A dummy connection is sufficient; these checks never open a database connection.
'<configuration><connectionStrings><add name="Khdconnection" connectionString="Data Source=unused;Initial Catalog=unused;Integrated Security=True" /></connectionStrings></configuration>' | Set-Content "$testExecutable.config"
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
& $compiler /nologo /target:exe "/out:$testExecutable" /r:System.Web.dll /r:System.Data.dll /r:System.Configuration.dll /r:System.Drawing.dll (Join-Path $repo 'TileMenu/StockOut.aspx.cs') (Join-Path $repo 'TileMenu/StockOut.aspx.designer.cs') (Join-Path $PSScriptRoot 'StockOutRegression.cs')
if ($LASTEXITCODE -ne 0) { throw 'Server regression test compilation failed.' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Server regression tests failed.' }
& node (Join-Path $PSScriptRoot 'stockout-client.test.js')
if ($LASTEXITCODE -ne 0) { throw 'Client regression tests failed.' }
