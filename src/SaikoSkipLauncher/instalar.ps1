# Saiko no sutoka - Skip Launcher: changes one byte (displayResolutionDialog) so Unity's window no longer shows up.
# Run it again to restore the original.
$ErrorActionPreference = 'Stop'
$hashOriginal = 'E45F4048653003E0E398E615F621DF2E6540D582C733F242F6A84E2C7CABB350'; $offset = 4384
$rel = 'Saiko no sutoka_Data\globalgamemanagers'
function Find-Game {
  $c = @($PSScriptRoot)
  $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
  if ($steam) {
    $c += Join-Path $steam 'steamapps\common\Saiko no sutoka'
    $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
    if (Test-Path -LiteralPath $vdf) { foreach ($m in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"')) { $c += Join-Path ($m.Groups[1].Value -replace '\\\\','\') 'steamapps\common\Saiko no sutoka' } }
  }
  foreach ($x in $c) { if (Test-Path -LiteralPath (Join-Path $x $rel)) { return $x } }
}
try {
  $game = Find-Game
  if (-not $game) { throw 'Game not found. Copy these files into the "Saiko no sutoka" folder and try again.' }
  if (Get-Process 'Saiko no sutoka' -ErrorAction SilentlyContinue) { throw 'Close the game first.' }
  $f = Join-Path $game $rel; $bak = "$f.orig"
  if ((Get-FileHash -LiteralPath $f -Algorithm SHA256).Hash -eq $hashOriginal) {
    Copy-Item -LiteralPath $f -Destination $bak -Force
    $b = [IO.File]::ReadAllBytes($f); $b[$offset] = 0; [IO.File]::WriteAllBytes($f, $b)
    Write-Host 'Done: the launcher window will not show up anymore. Run again to undo.' -ForegroundColor Green
  } elseif ((Test-Path -LiteralPath $bak) -and (Get-FileHash -LiteralPath $bak -Algorithm SHA256).Hash -eq $hashOriginal) {
    Copy-Item -LiteralPath $bak -Destination $f -Force
    Write-Host 'Original restored: the launcher window is back.' -ForegroundColor Yellow
  } else { throw 'This game version is not supported; nothing was changed.' }
} catch { Write-Host $_.Exception.Message -ForegroundColor Red }
