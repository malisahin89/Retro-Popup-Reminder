# Retro Popup — Prebuilt Build

This branch contains the prebuilt, self-contained Windows x64 executable.

- **Download:** [`RetroPopup.zip`](RetroPopup.zip)
- Unzip anywhere and run `RetroPopup.exe`.

No .NET runtime installation is required. Source code and documentation live on the [`main`](https://github.com/malisahin89/Retro-Popup-Reminder/tree/main) branch.

## MD5 checksums (v1.0.0)

| File | Size | MD5 |
|------|------|-----|
| `RetroPopup.zip` | 66.640.775 bytes | `F7EED377E36CAED9E3892E2393EEF772` |
| `RetroPopup.exe` (inside zip) | 163.909.350 bytes | `87810883A4A744E3E7BDA987E4073F19` |

Verify on Windows PowerShell:

```powershell
Get-FileHash .\RetroPopup.zip -Algorithm MD5
Get-FileHash .\RetroPopup.exe -Algorithm MD5
```
