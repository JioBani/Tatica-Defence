# Run in an existing PowerShell session. Returns sorted rows for Compare-Object.
# Only text-serialized direct script references and persistent callback names
# are recorded. Unity still needs to load the assets and invoke the callbacks.
[CmdletBinding()]
param(
    [string] $AssetsPath = (Join-Path $PSScriptRoot '../../Assets')
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $AssetsPath).ProviderPath

function Read-AssetGuid([string] $Path) {
    $meta = [IO.File]::ReadAllText("$Path.meta")
    if ($meta -notmatch '(?m)^guid: ([a-f0-9]{32})\s*$') {
        throw "Missing GUID in $Path.meta"
    }
    return $Matches[1]
}

$scripts = @{}
$files = Get-ChildItem -LiteralPath $root -Recurse -File | Where-Object {
    $_.FullName.Substring($root.Length + 1) -notmatch '^_Recovery[\\/]'
}
foreach ($file in $files) {
    if ($file.Extension -ne '.cs') { continue }
    $guid = Read-AssetGuid $file.FullName
    if ($scripts.ContainsKey($guid)) {
        throw "Duplicate script GUID $guid in $($file.FullName) and $($scripts[$guid])"
    }
    $scripts[$guid] = $file.FullName
}

$rows = foreach ($file in $files) {
    if ($file.Extension -notin '.unity', '.prefab', '.asset') { continue }
    $yaml = [IO.File]::ReadAllText($file.FullName)
    if (-not $yaml.StartsWith('%YAML')) { continue }
    $asset = Read-AssetGuid $file.FullName
    $owner = $null
    $target = $null
    foreach ($line in ($yaml -split '\r?\n')) {
        if ($line -match '^--- !u!\d+ &(-?\d+)') {
            $owner = $Matches[1]
            $target = $null
        } elseif ($line -match '^\s+m_Script: .*guid: ([a-f0-9]{32})') {
            $scriptGuid = $Matches[1]
            if ($scripts.ContainsKey($scriptGuid)) {
                "script $asset $owner $scriptGuid"
            }
        } elseif ($line -match '^\s*-\s+m_Target: (.+)$') {
            $target = $Matches[1]
        } elseif ($line -match '^\s+m_MethodName: (.+)$') {
            "callback $asset $owner $target $($Matches[1])"
            $target = $null
        }
    }
}
$rows | Sort-Object
