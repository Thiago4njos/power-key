<#
Gera dist\PowerKey-Loja-<versão>.msix para enviar à Microsoft Store. A Microsoft assina o pacote depois de aprovar.
Nome, Publisher e Autor são a identidade do produto 9NPN7XNP9NW6 no Partner Center. Não são segredos: vão dentro do pacote.
#>
param(
    [string]$Nome = 'ThiagoAnjos.POWERKEYacentosfceis',
    [string]$Publisher = 'CN=D9A2BCC3-C4FE-4802-BEFF-6BE506BBDDA7',
    [string]$Autor = 'Thiago Anjos',
    [string]$Titulo = 'POWER KEY: acentos fáceis', # nome reservado na loja
    [string]$Menu = 'POWER KEY' # nome no menu Iniciar
)
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot
$pasta = Join-Path $raiz 'dist\loja'
$sdk = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" | Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1
if (!$sdk) { throw 'Falta o SDK do Windows 10/11 (makeappx.exe).' }
function Rodar($exe) { & $exe @args | Out-Host; if ($LASTEXITCODE) { throw "$exe falhou ($LASTEXITCODE)" } }

if (Test-Path $pasta) { Remove-Item $pasta -Recurse -Force }
Rodar dotnet publish "$raiz\src\PowerKey" -c Release -r win-x64 '-p:Loja=true' -o $pasta --nologo -v q
Copy-Item "$PSScriptRoot\Assets" $pasta -Recurse

$versao = ([xml](Get-Content "$raiz\src\PowerKey\PowerKey.csproj" -Raw)).Project.PropertyGroup[0].Version + '.0'
$manifesto = Get-Content "$PSScriptRoot\AppxManifest.xml" -Raw
$campos = @{ Nome = $Nome; Publisher = $Publisher; Autor = $Autor; Titulo = $Titulo; Menu = $Menu; Versao = $versao }
foreach ($c in $campos.Keys) { $manifesto = $manifesto.Replace("{$c}", [Security.SecurityElement]::Escape($campos[$c])) }
Set-Content "$pasta\AppxManifest.xml" $manifesto -Encoding utf8

# Índice dos ícones em vários tamanhos.
$pri = Join-Path $sdk.Directory 'makepri.exe'
$cfg = Join-Path $raiz 'dist\priconfig.xml'
Rodar $pri createconfig /cf $cfg /dq pt-BR /o | Out-Null
# Sem isto, o makepri separa os ícones de 200% num pacote extra que não existe aqui.
$x = [xml](Get-Content $cfg -Raw)
$x.SelectNodes('//packaging') | ForEach-Object { [void]$_.ParentNode.RemoveChild($_) }
$x.Save($cfg)
Rodar $pri new /pr $pasta /cf $cfg /mn "$pasta\AppxManifest.xml" /of "$pasta\resources.pri" /o
Remove-Item $cfg

$saida = Join-Path $raiz "dist\PowerKey-Loja-$($versao -replace '\.0$').msix"
Rodar $sdk.FullName pack /d $pasta /p $saida /o
Get-Item $saida
