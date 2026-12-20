# Windows dependency license review

The 2026-12-19 Windows x64 preview included 19 NuGet packages plus the
.NET runtime pack for self-contained builds. The inventory excludes debug
symbols, build tools, tests and native assets for other platforms. Recheck
the final ZIP against its dependency manifest before approving distribution.

[Third-party notices](THIRD-PARTY-NOTICES.txt) preserve the seven package
texts listed below. For packages declaring MIT without a bundled license
file, sections 1, 5 and 6 use the standard MIT text and package attribution.

## Components in the size preview

| Component | Version | License evidence |
|---|---|---|
| EveWindowArranger.Desktop / .Core / .Windows | 0.9.0 in the subsequent locked package | GPLv3 text copied from the repository to `LICENSE.txt` |
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.FreeDesktop, .FreeDesktop.AtSpi, .HarfBuzz, .Native, .Remote.Protocol, .Skia, .Win32, .X11 | 12.2.1 | `.nuspec` MIT expression, “Copyright 2013-2026 © The AvaloniaUI Project”, repo commit `f82550b9…`. **No licence file in any of these 11 nupkgs** (verified) |
| Avalonia.Angle.Windows.Natives | 2.1.27548.20260419 | Packaged `LICENSE` (BSD-style, “Copyright 2018 The ANGLE Project Authors”), commit `1c898059…` |
| CommunityToolkit.Mvvm | 8.4.2 | `License.md` (MIT, © .NET Foundation and Contributors) + `ThirdPartyNotices.txt`, commit `35dfe7b1…` |
| SkiaSharp / HarfBuzzSharp (+ `.NativeAssets.Win32`) | 3.119.4 / 8.3.1.3 | Identical MIT `LICENSE.txt` (Xamarin/Microsoft) + identical 139,775-byte `THIRD-PARTY-NOTICES.txt` with 21 embedded components |
| MicroCom.Runtime | 0.11.7 | `.nuspec` MIT expression only, “Copyright 2021 © Nikita Tsukanov”, commit `cd2fa3c8…`; no licence file in package |
| Tmds.DBus.Protocol | 0.94.1 | `.nuspec` MIT expression only, copyright “Tom Deseyn”, commit `b4a7fed0…`; no licence file in package |
| **CONDITIONAL** Microsoft.NETCore.App.Runtime.win-x64 | 10.0.16 | Runtime-pack `LICENSE.TXT` (MIT, © .NET Foundation and Contributors) + `THIRD-PARTY-NOTICES.TXT` (83,209 B, 47 sections incl. Unicode/ICU/Brotli/MsQuic/mimalloc). No “GPL” string anywhere in that file (grep) |

## Verbatim sources

| File | Bytes | SHA-256 | Section |
|---|---:|---|---|
| `.tools/avalonia/packages/avalonia.angle.windows.natives/2.1.27548.20260419/LICENSE` | 1,675 | 54AFF7276217DF9F6B5181613999D208C9E40D2B1D51BF55217837E6871A4A63 | §2 |
| `.tools/avalonia/packages/communitytoolkit.mvvm/8.4.2/License.md` | 1,158 | 651997EF19DBB9ECB8DD660DBC86444A65AF21F18CFE08DAA69BF201CD5CFDFC | §3.1 |
| `.tools/avalonia/packages/communitytoolkit.mvvm/8.4.2/ThirdPartyNotices.txt` | 8,600 | 7774F8B0AB66BFB47EC154CE24A2D6D574FEBC44A74D940B8A037D1C56756163 | §3.2 |
| `.tools/avalonia/packages/skiasharp/3.119.4/LICENSE.txt` (= HarfBuzzSharp's, hash-equal) | 1,129 | 89101E35A8C66FD4D6DFFC1763259161D35CB564C169714EC227A768C89F2938 | §4.1 |
| `.tools/avalonia/packages/skiasharp.nativeassets.win32/3.119.4/THIRD-PARTY-NOTICES.txt` (= HarfBuzzSharp win32's, hash-equal; reproduced once) | 139,775 | 21504C46C4C58AA64C1055BD2DCBC5F9A136B4B8C412ED3CC6740E22C5B127F5 | §4.2 |
| `.tools/avalonia/packages/microsoft.netcore.app.runtime.win-x64/10.0.16/LICENSE.TXT` | 1,139 | D7A68596AB69B06F51CA278A6545148E4269A9381C26D597C13DF5D88E08CF5B | §7.1 (conditional) |
| `.tools/avalonia/packages/microsoft.netcore.app.runtime.win-x64/10.0.16/THIRD-PARTY-NOTICES.TXT` | 83,209 | 30223B42688D7BD349B4DCF0008EE14B4F2364A6A7FC504EE2E4276F873C7E20 | §7.2 (conditional) |

## Checks remaining before distribution

- Confirm which native components the SkiaSharp and HarfBuzzSharp Windows
  builds include. Their shared notices span multiple platforms. In particular,
  check the GIF decoder license options, FreeType terms and any inclusion of
  libmicrohttpd. Establish applicable source and relinking obligations from
  the upstream build configuration before approving the source archive.
- Preserve both ANGLE notices. The Avalonia native package and Skia include
  different attributions. Check embedded assets against their package licenses.
- Self-contained builds redistribute runtime pack files. Check their MIT
  license and embedded notices against the final payload. The SDK itself
  is a build tool and its aggregate notices describe different components.
- Confirm the GPL text, third-party notices, corresponding sources and exact
  dependency versions against the final archives. The previews are unsuitable
  for distribution.
