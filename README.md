# FreeCut

Быстрая обрезка фото прямо из контекстного меню Проводника: правой кнопкой по изображению → **Кадрировать** → выделить область → **Обрезать**. Рядом появляется `имя (cut).расширение`, оригинал не трогается.

## Установка в систему
Скачайте `FreeCutSetup.exe` из [релизов](https://github.com/MrAlexFreeman/FreeCut/releases) и запустите — меню появится для всех пользователей (HKLM). Удаление — через «Установка и удаление программ».

## Portable
`FreeCut-portable.zip` из релизов: распакуйте, запустите `install.ps1` (меню для текущего пользователя, путь до папки с exe). Удаление: `install.ps1 -Uninstall`.

## Сборка из исходников
```
csc /noconfig /target:winexe /out:FreeCut.exe FreeCut.cs /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" /r:System.Xaml.dll
```
Инсталлер собирается Inno Setup: `ISCC.exe setup.iss`.
