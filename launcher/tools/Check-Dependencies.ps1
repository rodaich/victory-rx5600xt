param([switch]$OpenMissing)
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
$settingsPath = Join-Path $env:LOCALAPPDATA 'OldWolf\settings.json'
$gameFolder = $null
if(Test-Path $settingsPath){
  try { $gameFolder = (Get-Content $settingsPath -Raw | ConvertFrom-Json).GameFolder } catch {}
}
$game = if($gameFolder){Join-Path $gameFolder 'game_scarlett_master.exe'}else{$null}
$checks = [System.Collections.Generic.List[object]]::new()

function Add-Check([string]$Name,[bool]$Ok,[string]$Detail,[string]$Url='') {
  $checks.Add([pscustomobject]@{Name=$Name;Status=if($Ok){'OK'}else{'MISSING / CHECK'};Detail=$Detail;Url=$Url})
}


function Get-PeMachine([string]$Path) {
  if(-not (Test-Path -LiteralPath $Path -PathType Leaf)){ return $null }
  try {
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    if($bytes.Length -lt 256 -or $bytes[0] -ne 0x4D -or $bytes[1] -ne 0x5A){ return $null }
    $pe = [BitConverter]::ToInt32($bytes,0x3c)
    if($pe -lt 0 -or $pe + 6 -gt $bytes.Length){ return $null }
    if($bytes[$pe] -ne 0x50 -or $bytes[$pe+1] -ne 0x45 -or $bytes[$pe+2] -ne 0 -or $bytes[$pe+3] -ne 0){ return $null }
    return [BitConverter]::ToUInt16($bytes,$pe+4)
  } catch { return $null }
}

Add-Check 'Game executable' ([bool]($game -and (Test-Path $game))) $(if($game -and (Test-Path $game)){$game}else{'Choose the folder containing your own game files in OldWolf.exe first.'})
Add-Check 'VIctory runtime' (Test-Path (Join-Path $root 'victory\victory.exe')) 'victory\victory.exe'
$agilityCore = Join-Path $root 'victory\D3D12\D3D12Core.dll'
$agilityMachine = Get-PeMachine $agilityCore
$agilityOk = ($agilityMachine -eq 0x8664)
$agilityDetail = if($agilityOk){'x64 PE verified: victory\D3D12\D3D12Core.dll'}elseif($agilityMachine -eq 0xAA64){'WRONG ARCHITECTURE: ARM64 D3D12Core.dll in an x64 package. Replace with build\native\bin\x64\D3D12Core.dll from Microsoft.Direct3D.D3D12 1.620.2.'}elseif($null -eq $agilityMachine){'Missing or invalid D3D12Core.dll. Reinstall the x64 Agility SDK file.'}else{('Wrong PE machine 0x{0:X4}; expected x64 (0x8664).' -f $agilityMachine)}
Add-Check 'DirectX 12 Agility SDK (x64)' $agilityOk $agilityDetail 'https://devblogs.microsoft.com/directx/directx12agility/'
Add-Check 'AMD FidelityFX upscaler (optional)' (Test-Path (Join-Path $root 'fidelityfx\amd_fidelityfx_upscaler_dx12.dll')) 'Required only when FSR upscaling is enabled.' 'https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/releases'
Add-Check 'AMD FidelityFX frame generation (optional)' (Test-Path (Join-Path $root 'fidelityfx\amd_fidelityfx_framegeneration_dx12.dll')) 'Required only when frame generation is enabled.' 'https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/releases'
Add-Check 'AMD Adrenalin driver' ([bool](Get-CimInstance Win32_VideoController -ErrorAction SilentlyContinue | Where-Object {$_.Name -match 'AMD|Radeon'})) 'AMD Radeon adapter detected. Install a current Adrenalin driver if Direct3D 12 fails.' 'https://www.amd.com/en/support/download/drivers.html'
Add-Check '.NET is bundled' (Test-Path (Join-Path $root 'OldWolf.exe')) 'Launcher is published self-contained; separate .NET Desktop Runtime installation should not be required.'
Add-Check 'VC++ runtime' ([bool](Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64' -ErrorAction SilentlyContinue)) 'Visual C++ 2015-2022 x64 runtime registry entry.' 'https://aka.ms/vs/17/release/vc_redist.x64.exe'

$pluginDirs = @()
if($gameFolder){$pluginDirs += (Join-Path $gameFolder 'plugins'); $pluginDirs += (Join-Path $gameFolder 'mods')}
$pluginFiles = @()
foreach($dir in $pluginDirs){ if(Test-Path $dir){ $pluginFiles += Get-ChildItem $dir -File -Recurse -ErrorAction SilentlyContinue } }
$asiFiles = @()
if($gameFolder -and (Test-Path $gameFolder)){ $asiFiles = @(Get-ChildItem $gameFolder -Filter '*.asi' -File -ErrorAction SilentlyContinue) }
Write-Host ''
Write-Host 'OLD WOLF - DEPENDENCY / PLUGIN SCAN' -ForegroundColor Cyan
$checks | Format-Table -AutoSize -Wrap
Write-Host ''
Write-Host 'Game plugin scan:' -ForegroundColor Cyan
if($pluginFiles.Count -eq 0 -and $asiFiles.Count -eq 0){
  Write-Host 'No external plugins/mods found. This VIctory runtime does not require ASI/ScriptHook plugins to start.' -ForegroundColor Green
}else{
  Write-Host ("Found {0} files in plugins/mods and {1} root ASI files." -f $pluginFiles.Count,$asiFiles.Count)
  Write-Host 'These are user-installed add-ons, not mandatory VIctory dependencies. Do not install random DLLs from unofficial sites.'
}
if($OpenMissing){
  $checks | Where-Object {-not $_.Status.StartsWith('OK') -and $_.Url} | ForEach-Object {
    Write-Host ("Opening official source: {0}" -f $_.Name) -ForegroundColor Yellow
    Start-Process $_.Url
  }
}
