param([switch]$ShowFiles)
$ErrorActionPreference = 'SilentlyContinue'
$local = [Environment]::GetFolderPath('LocalApplicationData')
$roaming = [Environment]::GetFolderPath('ApplicationData')
$candidates = @(
  @{Name='Old Wolf RX5600XT (this launcher)';Path=(Join-Path $local 'OldWolf\cache');Compatible=$true},
  @{Name='VIctory generic';Path=(Join-Path $local 'victory\cache');Compatible=$false},
  @{Name='Old Wolf RX580 fork';Path=(Join-Path $local 'victory-rx580\cache');Compatible=$false},
  @{Name='Launcher do Rafa local data';Path=(Join-Path $local 'LauncherDoRafa');Compatible=$false},
  @{Name='ReVIctory';Path=(Join-Path $local 'revictory');Compatible=$false},
  @{Name='Cool Fox';Path=(Join-Path $local 'cool_fox');Compatible=$false},
  @{Name='ScarlettPort';Path=(Join-Path $local 'scarlett');Compatible=$false},
  @{Name='Sixmoon';Path=(Join-Path $local 'sixmoon');Compatible=$false},
  @{Name='Mandy / Leonida';Path=(Join-Path $local 'Leonida\\d3d12');Compatible=$false},
  @{Name='Donnie Alpha';Path=(Join-Path $local 'donnie-alpha');Compatible=$false},
  @{Name='Donnie Alpha AMD';Path=(Join-Path $local 'donnie-alpha-amd');Compatible=$false},
  @{Name='AMD DirectX shader cache';Path=(Join-Path $local 'AMD\DxCache');Compatible=$false},
  @{Name='Windows Direct3D shader cache';Path=(Join-Path $local 'D3DSCache');Compatible=$false},
  @{Name='NVIDIA DX cache';Path=(Join-Path $local 'NVIDIA\DXCache');Compatible=$false},
  @{Name='NVIDIA GL cache';Path=(Join-Path $local 'NVIDIA\GLCache');Compatible=$false}
)
Write-Host 'OLD WOLF - CACHE DISCOVERY' -ForegroundColor Cyan
foreach($item in $candidates){
  if(Test-Path $item.Path){
    $files = @(Get-ChildItem $item.Path -File -Recurse -ErrorAction SilentlyContinue)
    $bytes = ($files | Measure-Object Length -Sum).Sum
    if($null -eq $bytes){$bytes=0}
    $status = if($item.Compatible){'same launcher cache; reused in place'}else{'detected only; format/build compatibility not proven'}
    [pscustomobject]@{Source=$item.Name;Files=$files.Count;SizeGB=[math]::Round($bytes/1GB,2);Status=$status;Path=$item.Path} | Format-List
    if($ShowFiles){$files | Select-Object -First 20 FullName,Length | Format-Table -AutoSize}
  }
}
Write-Host 'Safety: caches from other launchers are never copied automatically.' -ForegroundColor Yellow
Write-Host 'Shader/pipeline caches are tied to translator build, GPU and driver. Reusing foreign cache blobs can crash or corrupt rendering.'
