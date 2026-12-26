<img src="marke/wut-schriftzug.svg" alt="WUT – Win Utility Tools" width="465">

# WUT – Win Utility Tools

**English** | [Deutsch](README.de.md)

[![CI](https://github.com/nilszh/win-utility-tools/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/nilszh/win-utility-tools/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/nilszh/win-utility-tools?label=release&color=0d9488)](https://github.com/nilszh/win-utility-tools/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/nilszh/win-utility-tools/total?label=downloads&color=8b5cf6)](https://github.com/nilszh/win-utility-tools/releases)
[![License: all rights reserved](https://img.shields.io/badge/license-all%20rights%20reserved-64748b)](LICENSE)
[![Windows 11](https://img.shields.io/badge/Windows-11-0078d4)](#get-started)
[![C#](https://img.shields.io/badge/C%23-.NET%20Framework%204.8-512bd4)](src)

[**Download**](https://github.com/nilszh/win-utility-tools/releases/latest) · [**Website**](https://wut.nilszh.de) · [Changelog](https://wut.nilszh.de/changelog) · [Suggest a program or feature](https://github.com/nilszh/win-utility-tools/issues/new/choose) · [Ko-fi](https://ko-fi.com/nilszh)

Install programs, tweak Windows, clean up, and find drivers. All in one window, in English or German, for Windows 11.

## Get started

Download the setup from [Releases](https://github.com/nilszh/win-utility-tools/releases/latest):

- **`WinUtilityTools-Setup.exe`** installs WUT for everyone on this PC, with an entry in the Start menu and under “Installed apps”.
- `WinUtilityTools-Portable.zip` is for USB drives. Unzip it completely first and then start the .exe from the new folder, not from inside the ZIP. All data stays in the `WUT-Data` folder next to it. Settings apply on every PC, history and backups are kept separately for each PC.
- `WinUtilityTools.exe` is the program as a single file. It shares its settings with an installed WUT.

Or run this in PowerShell. It downloads the single file, verifies its checksum, and starts it:

```powershell
irm https://raw.githubusercontent.com/nilszh/win-utility-tools/main/start.ps1 | iex
```

The program needs administrator rights. The files are not signed, so Windows SmartScreen may warn you the first time you start one. Every release lists their SHA256 checksums.

The setup and the uninstaller also work silently with `/S`. `/D=C:\Folder` sets the folder and has to come last. The exit code is 0 if everything worked, 87 for wrong arguments, 1603 for an error, 1605 if WUT is not installed, and 1618 if WUT is still open.

WUT starts in English. To switch to German, click the gear in the lower left (**Settings**) and choose **Deutsch** at the top.

## Features

- **Overview and Hardware:** motherboard, graphics card, processor, memory, and more, with a button that opens the manufacturer's driver page
- **Programs:** install and update through WinGet or the Microsoft Store, a few directly from GitHub or the manufacturer. Save your selection to a file and load it again. Programs you already have are grayed out.
- **Uninstall:** every program on your PC, including those that are not in the list. If you want, WUT then looks for leftovers such as folders, registry keys, shortcuts, and services. Only what clearly belongs to the program is preselected. WUT deletes leftovers only after creating a fresh restore point. Folders and shortcuts go to the Recycle Bin, other entries can be restored from the history.
- **Tweaks:** privacy, ads, File Explorer, taskbar, games, and system
- **Startup:** choose what starts with Windows. Broken entries, for example ones whose program is gone, are marked and can be cleaned up together. You can delete any entry and bring it back from the history.
- **Windows apps, Windows Update, Tools, and Cleanup**
- **Installation package:** choose programs, tweaks, and Windows apps and save them as a single .bat for another PC. See [below](#installation-package).
- **Windows ISO:** download Windows 11 from Microsoft and make your own installation medium from it or from an ISO you already have: without preinstalled apps, with the drivers of this PC, or with the tweaks and programs you choose. See [below](#windows-iso).
- **Restore:** create, load, and delete restore points. The program creates one before every change to the system, unless you clear the check box in the confirmation.
- **Updates:** at startup, the program checks GitHub for a new version and installs it if you want. You can turn this check off. Click the version in the lower left to check manually, install the update, or switch to an older version (0.4.0 or later, 0.7.0 or later in the portable version). The three icons below it lead to the GitHub project, the website, and Ko-fi.
- **History:** your previous values are backed up before every tweak, and you can restore them. The same goes for deleted startup entries and for leftovers that are not in the Recycle Bin.

Nothing changes right away. Everything you choose is queued in the lower right and shown with its old and new value before you apply it. Tools are the exception: each one starts on its own after you confirm.

## Installation package

On the “Installation package” page, choose what another PC should get. “Save package” turns your selection into one readable .bat file. It runs on any PC with Windows 11, without WUT. Double-click it, or run it with `/S` to skip its questions.

- It asks for administrator rights itself, installs programs through WinGet, and skips what is already there. If something fails, it moves on. It never restarts the PC.
- Before it changes registry values or services, it saves the old values in a .reg file. Commands, such as turning off hibernation, can't be saved that way, so the log names the command to undo them. The log and the .reg file are in `%ProgramFiles%\WUT Package`.
- Exit codes: 0 = everything worked, 1 = something failed, 2 = canceled, 3 = not Windows 11.
- Not included: programs that come straight from the developer or from GitHub, startup entries, updates, uninstalling, cleanup, and undoing tweaks. Programs that can't go into it are locked in the list, with the reason.
- It doesn't matter what this PC already has: you can choose programs that are installed here and tweaks that are already on. Choosing changes nothing on this PC and is separate from the queued changes. “Add queued entries” copies those into your selection. WUT forgets the selection when you close it.
- The file isn't signed, so Windows may show a warning if you download it.

## Windows ISO

Let WUT download Windows 11, or choose an original ISO you already have. WUT only reads the original and saves the result as a new ISO file.

- “Download” asks the same Microsoft service as the Media Creation Tool and sends nothing about your PC. As with every download, Microsoft sees your IP address. You choose the language and x64 or ARM64. You need a valid license to use Windows.
- Microsoft offers this file as an ESD, not as an ISO. WUT compares it with the size and SHA-256 checksum from Microsoft's list and then builds a complete ISO from it, with all editions in the file. This takes a while and needs about 25 GB of free space on a drive with NTFS or exFAT. Only the ISO remains.
- You can stop the download and continue it later. If Microsoft's service can't be reached, the finished ISO is still available on Microsoft's website.
- The new ISO holds the same files as the original, plus an answer file for Windows Setup (`Autounattend.xml`) and, if you want, your drivers in `$WinPEDriver$`.
- You still choose the drive and the edition yourself in Windows Setup. WUT never adds passwords or product keys.
- Under “Windows setup” you can choose more, all off by default: create a local account, set up without internet, skip the privacy questions, prevent automatic device encryption, and bypass the hardware check. Microsoft doesn't support the last one, and updates may not arrive.
- The local account starts without a password. Restart after the first sign-in, and Windows asks for a new one. The account name is in the answer file, so anyone with the ISO can read it.
- Settings that belong to an account apply to the one that signs in first. You choose programs and tweaks right on this page, with their own selection, even if this PC already has them.
- The programs you choose aren't in the ISO themselves. The answer file only contains the installation package, which opens in its own window after the first sign-in and needs the internet. As long as something is missing, the shortcut “WUT finish setup” stays on the desktop.
- WUT doesn't write to USB drives. Use a tool of your choice to put the ISO on one. That erases the USB drive.
- Try the ISO out in a virtual machine before you need it. If Windows Setup has trouble with a driver, create the ISO again without drivers.

## Moving from “Windows Utility Tools”

That was WUT's name up to version 0.3.1. Those versions can't find 0.4.0 or later themselves, so download the latest version manually once. WUT takes over your settings, backed-up values, and history the first time it starts and leaves the old ones in place. Versions before 0.4.0 are only available manually from [Releases](https://github.com/nilszh/win-utility-tools/releases).

## Programs directly from the manufacturer

WUT downloads NVIDIA App, AMD Software, Roblox, Overwolf, and OP.GG directly from their manufacturers, because WinGet doesn't offer them in a usable form. It only connects to them when you install one of these programs. As with any download, the manufacturer sees your IP address.

Before the installer starts, WUT checks that every address belongs to the manufacturer and that the file has a valid digital signature from that company. NVIDIA App and AMD Software also have to match a fixed checksum. If anything is wrong, WUT starts nothing and deletes the file.

## Icons

The program reads the icons of installed programs from your PC. It downloads the others from Google, DuckDuckGo, GitHub, or Microsoft the first time it starts and saves them in `%LOCALAPPDATA%\Win Utility Tools\Icons`, or in `WUT-Data\Icons` in the portable version. This repository contains no third-party logos.

## Adding to the lists

The lists are JSON files in `daten/`. Every text appears twice, English first, then German.

- **Program** (`programme.json`): `["WinGet ID", "Name", "English description", "German description"]`. It also needs an entry in `icons.json` with the program's website or the address of an image.
- **Program directly from the manufacturer** (`direkt.json`): the ID `direkt:name` in `programme.json` points to an entry with the address, allowed servers (`hosts`), and signing company (`firma`). `version` and `sha256` belong together. Leave both out if the address always delivers the latest version.
- **Windows app** (`windows-apps.json`): `["Package", "English name", "German name", "English description", "German description"]`
- **Tweak or tool** (`tweaks.json`, `werkzeuge.json`): `"name": ["English", "German"]`, and the same for `text` and `knopf` (the button). A registry entry has the form `path|name|new value|Windows default|type`. An empty default means that the value normally doesn't exist, and type `s` stands for text.
- **Group** (`gruppen.json`): the name shown for each group. The German name in the lists is only the key.
- **Commands and web addresses:** use `«english|german»` for the parts that differ.

The order doesn't matter, because the program sorts everything from A to Z in the selected language. The tests report any text that is missing in one language.

## Building

Windows 11 comes with everything you need, so there is nothing to install:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Version 1.0.0
powershell -ExecutionPolicy Bypass -File build.ps1 -Test; .\ausgabe\Tests.exe
```

A tag such as `v1.0.0` builds the setup, the portable version, and the single .exe on GitHub and publishes them as a release.

## Legal

WUT is a private project and is not affiliated with Microsoft. Windows is a trademark of Microsoft.

All rights reserved, see [LICENSE](LICENSE). The names and trademarks of the listed programs belong to their owners.
