# Retro Popup — Prebuilt Build

This branch contains the prebuilt, self-contained Windows x64 executable.

- **Download:** [`RetroPopup.zip`](RetroPopup.zip)
- Unzip anywhere and run `RetroPopup.exe`.

No .NET runtime installation is required. Source code and documentation live on the [`main`](https://github.com/malisahin89/Retro-Popup-Reminder/tree/main) branch.

## MD5 checksums (v1.0.0)

| File | Size | MD5 |
|------|------|-----|
| `RetroPopup.zip` | 66.691.065 bytes | `499F71E757DAF55E9DED7B0A20115B85` |
| `RetroPopup.exe` (inside zip) | 163.483.366 bytes | `9F8706B96E9813BDC54D93655493CBC6` |

Verify on Windows PowerShell:

```powershell
Get-FileHash .\RetroPopup.zip -Algorithm MD5
Get-FileHash .\RetroPopup.exe -Algorithm MD5
```
