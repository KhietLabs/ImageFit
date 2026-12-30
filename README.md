# KhietLabs ImageFit · Windows x64

**Zero-dependency native Windows batch photo resizer, EXIF/GPS metadata sanitizer, and target-KB optimizer** · English & Tiếng Việt

**[Download ImageFit 0.2.0 Windows x64 ZIP](https://github.com/KhietLabs/ImageFit/releases/download/v0.2.0/ImageFit-0.2.0-windows-x64.zip)** · [Guide](https://khietlabs.github.io/imagefit/) · [Hướng dẫn tiếng Việt](https://khietlabs.github.io/imagefit/vi.html) · [Privacy](https://khietlabs.github.io/imagefit/privacy.html)

<a href="https://khietlabs.github.io/imagefit/"><img src="https://khietlabs.github.io/imagefit.png" width="760" alt="KhietLabs ImageFit batch preview and output byte inspection on Windows"></a>

## Highlights (v0.2.0)

- **100% Offline & Zero-Dependency (.NET Framework 4.8 WPF):** Standalone ~60 KB native executable (ImageFit.exe) compiled deterministically with Roslyn. No installer, no account, no network calls.
- **Automatic EXIF & GPS Stripping:** Reconstructs clean Bgra32 pixel frames (src/Imaging.cs), removing camera EXIF, GPS coordinates, and embedded text tags before encoding.
- **Deterministic Max-KB JPEG Ceiling:** Optional byte-size cap runs binary search across JPEG quality (35..Q) to hit marketplace upload limits without silent downscaling.
- **Marketplace Presets & Preflight Preview:** 1:1 (1080×1080), 1:1 (2000×2000), 16:9 (1920×1080), 4:3 (1600×1200) presets, PNG transparency preservation, white-matte JPEG compositing, and atomic .tmp file writes that never overwrite your originals.

## Build from Source

`powershell
python build.py
`

## Package Verification

**SHA-256 · ImageFit-0.2.0-windows-x64.zip**

$ifHash

Copyright © 2026 KhietLabs. All rights reserved.
