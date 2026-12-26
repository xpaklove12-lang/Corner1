param([switch]$Staged)
$ErrorActionPreference = 'Stop'
$root = 'Assets/Localization/Tables'
$files = if ($Staged) { git ls-files -- "$root/*.asset" } else {
    Get-ChildItem $root -Filter '*.asset' | ForEach-Object { "$root/$($_.Name)" }
}
$tables = @{}
$owners = @{}
$keys = [Collections.Generic.HashSet[string]]::new()
foreach ($file in $files) {
    $raw = if ($Staged) { (git show ":$file") -join "`n" } else { Get-Content -LiteralPath $file -Raw -Encoding UTF8 }
    if (!$raw -or $raw -match '(?m)^(<<<<<<<|=======|>>>>>>>)' -or
        [regex]::Matches($raw, '(?m)^  references:').Count -ne 1 -or
        $raw -match '(?ms)^  references:.*^  - m_Id:') { throw "Invalid merge or references block in $file" }
    $ids = [Collections.Generic.HashSet[string]]::new()
    foreach ($match in [regex]::Matches($raw, '(?m)^  - m_Id: (\d+)\r?$')) {
        $id = $match.Groups[1].Value
        if ($id -eq '0' -or !$ids.Add($id)) { throw "Duplicate or invalid ID $id in $file" }
    }
    $tables[$file] = $ids
    if ($file -like '* Shared Data.asset') {
        foreach ($id in $ids) {
            if ($owners.ContainsKey($id)) { throw "ID $id used in $file and $($owners[$id])" }
            $owners[$id] = $file
        }
        $entries = [regex]::Matches($raw, '(?m)^    m_Key: ([^\r\n]+)')
        if ($entries.Count -ne $ids.Count) { throw "Missing key in $file" }
        foreach ($entry in $entries) {
            $key = $entry.Groups[1].Value.Trim()
            if (!$key -or !$keys.Add($key)) { throw "Invalid or duplicate key $key in $file" }
        }
    } elseif ($file -match '_(ko|en|ja)\.asset$') {
        if ([regex]::Matches($raw, '(?m)^    m_Localized:').Count -ne $ids.Count -or
            ($file -like '*_ko.asset' -and $raw -match '(?m)^    m_Localized:[ \t]*(""|null)?\r?$')) {
            throw "Missing localized value in $file"
        }
    }
}
if (!$owners.Count) { throw 'No localization keys found' }
$remaining = [Collections.Generic.HashSet[string]]::new([string[]]$files)
foreach ($file in $files) {
    if ($file -notlike '* Shared Data.asset') { continue }
    $prefix = $file -replace ' Shared Data\.asset$', ''
    foreach ($suffix in @(' Shared Data', '', '_ko', '_en', '_ja')) {
        $path = "$prefix$suffix.asset"
        if (!$remaining.Remove($path)) { throw "Missing $path" }
        if (!$tables[$path].IsSubsetOf($tables[$file])) { throw "Unknown key ID in $path" }
        if ($suffix -eq '_ko' -and !$tables[$path].SetEquals($tables[$file])) { throw "Missing Korean entry in $path" }
    }
}
if ($remaining.Count) { throw "Orphan localization files: $remaining" }
Write-Host "Localization OK ($($owners.Count) keys)"
