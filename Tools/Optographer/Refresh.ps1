param(
    [string]$Folder = (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Epic_Resources\2thproject_resources\Optographer'),
    [switch]$UpdateModel,
    [string]$Blender = 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe',
    [string]$UnityCli = (Join-Path $env:LOCALAPPDATA 'Unity\bin\unity.exe')
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$art = Join-Path $project 'Assets\Arts\Investigation\Opto'
$cache = Join-Path $project 'Builds\OptoSwap\Prepared'
$scene = Join-Path $project 'Assets\Scenes\CoreLoop\Investigation.unity'

function Invoke-OptographerImport([string]$File) {
    $result = & $UnityCli command script eval --file "Tools/Optographer/$File.cs" --project-path $project --format json
    if ($LASTEXITCODE -ne 0) { throw ($result -join [Environment]::NewLine) }
    $reply = ($result -join [Environment]::NewLine) | ConvertFrom-Json
    if (-not $reply.success) { throw $reply.error }
    $reply.result
}

Push-Location $project
try {
    $files = foreach ($set in 'M_OptoBody', 'MI_ComputerCards_A01') {
        $channels = @('AlbedoTransparency', 'Normal', 'MetallicSmoothness')
        if ($set -eq 'M_OptoBody') { $channels += 'Emission' }
        foreach ($channel in $channels) {
            Get-Item -LiteralPath (Join-Path $Folder "Texture\Opto_${set}_$channel.png")
        }
    }
    if (-not (Test-Path -LiteralPath $UnityCli)) { throw 'Specify the installed Unity CLI using -UnityCli.' }
    if ($UpdateModel) {
        $model = Get-Item -LiteralPath (Join-Path $Folder 'Opto.fbx')
        $prepare = Join-Path $PSScriptRoot 'PrepareModel.py'
        $key = (Get-FileHash -LiteralPath $model.FullName).Hash.Substring(0,20) + (Get-FileHash -LiteralPath $prepare).Hash.Substring(0,20)
        $output = Join-Path $cache $key
        $stamp = Join-Path $cache 'source.txt'
        $required = 'Board.bin','Chassis.bin','Optics.bin','Marks.bin','Dial.bin','Wing_1.bin','Wing_2.bin','Wing_1.pivot','Wing_2.pivot'
        $missing = $required | Where-Object { -not (Test-Path -LiteralPath (Join-Path $output $_)) }
        if ($missing -or !(Test-Path -LiteralPath $stamp) -or (Get-Content -LiteralPath $stamp -Raw).Trim() -ne $key) {
            & $Blender --background --factory-startup --disable-autoexec --python-exit-code 1 -t 6 --python $prepare -- $model.FullName $output
            if ($LASTEXITCODE -ne 0) { throw 'Blender conversion failed. Unity was not modified.' }
            Set-Content -LiteralPath $stamp -Value $key -Encoding Ascii
        }
    }
    $backup = Join-Path $project ('Builds\OptoSwap\Backup-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
    New-Item -ItemType Directory -Path $backup | Out-Null
    Copy-Item -LiteralPath $art -Destination $backup -Recurse
    Copy-Item -LiteralPath $scene -Destination $backup
    Write-Output "Backup $backup"
    foreach ($file in $files) {
        $target = Join-Path $art ('Texture\' + $file.Name)
        if (!(Test-Path -LiteralPath $target) -or (Get-FileHash -LiteralPath $target).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash) {
            Copy-Item -LiteralPath $file.FullName -Destination $target
        }
    }
    Invoke-OptographerImport 'ApplyTextures'
    if ($UpdateModel) { Invoke-OptographerImport 'ApplyModel' }
}
finally { Pop-Location }
