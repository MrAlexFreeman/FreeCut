param([switch]$Uninstall)
$ErrorActionPreference = "Stop"
$base = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe = Join-Path $base "FreeCut.exe"
$label = "Кадрировать"
$root = "HKCU:\Software\Classes\SystemFileAssociations\image\shell\$label"
if ($Uninstall) {
  Remove-Item -Path $root -Recurse -Force -ErrorAction SilentlyContinue
  Write-Output "Меню «Кадрировать» удалено."
  return
}
New-Item -Path $root -Force | Out-Null
Set-ItemProperty -Path $root -Name "(default)" -Value $label
Set-ItemProperty -Path $root -Name "Icon" -Value $exe
New-Item -Path "$root\command" -Force | Out-Null
Set-ItemProperty -Path "$root\command" -Name "(default)" -Value ('"' + $exe + '" "%1"')
Write-Output "Меню «Кадрировать» установлено для изображений."
Write-Output "Проводник: правой кнопкой по картинке → Кадрировать."
