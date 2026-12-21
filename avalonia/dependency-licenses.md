# Windows dependency license review

The 2026-12-19 Windows x64 preview included 19 NuGet packages plus the
.NET runtime pack for self-contained builds. The inventory excludes debug
symbols, build tools, tests and native assets for other platforms. Recheck
the final ZIP against its dependency manifest before approving distribution.

[Third-party notices](THIRD-PARTY-NOTICES.txt) preserve the seven package
texts listed below. Sections 1, 5 and 6 include the pinned upstream licenses
for Avalonia, MicroCom and Tmds.DBus, including their copyright holders.
Section 8 includes the Apache 2.0 license for Wuffs. Keep both ANGLE texts
and the complete cross-platform Skia/HarfBuzz notices to preserve attribution.
References to components in those notices alone do not establish inclusion.

The M3 installer build adds a twentieth package, Velopack. Its .NET 10
library has no additional NuGet dependencies. Section 9 preserves the MIT
license from the commit named by the pinned NuGet package. Review the
native launcher, Setup and Update.exe separately before release.

## Components in the Windows payload

| Component | Version | License evidence |
|---|---|---|
| Velopack | 1.2.161 | MIT. [Upstream license at the NuGet source revision](https://github.com/velopack/velopack/blob/92d6a1c91716729d449034df5c50307dcce39493/LICENSE). Preserve both copyright notices and the permission text. |
| EveWindowArranger.Desktop / .Core / .Windows | 0.9.0 in the subsequent locked package | MPL 2.0 text copied from the repository to `LICENSE.txt` |
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.FreeDesktop, .FreeDesktop.AtSpi, .HarfBuzz, .Native, .Remote.Protocol, .Skia, .Win32, .X11 | 12.2.1 | `.nuspec` MIT expression, “Copyright 2013-2026 © The AvaloniaUI Project”, repo commit `f82550b9…`. **No licence file in any of these 11 nupkgs** (verified) |
| Avalonia.Angle.Windows.Natives | 2.1.27548.20260419 | Packaged `LICENSE` (BSD-style, “Copyright 2018 The ANGLE Project Authors”), commit `1c898059…` |
| CommunityToolkit.Mvvm | 8.4.2 | `License.md` (MIT, © .NET Foundation and Contributors) + `ThirdPartyNotices.txt`, commit `35dfe7b1…` |
| SkiaSharp / HarfBuzzSharp (+ `.NativeAssets.Win32`) | 3.119.4 / 8.3.1.3 | Identical MIT `LICENSE.txt` (Xamarin/Microsoft) + identical 139,775-byte `THIRD-PARTY-NOTICES.txt` with 21 embedded components |
| MicroCom.Runtime | 0.11.7 | `.nuspec` MIT expression only, “Copyright 2021 © Nikita Tsukanov”, commit `cd2fa3c8…`; no licence file in package |
| Tmds.DBus.Protocol | 0.94.1 | `.nuspec` MIT expression only, copyright “Tom Deseyn”, commit `b4a7fed0…`; no licence file in package |
| Microsoft.NETCore.App.Runtime.win-x64 | 10.0.16 | Runtime-pack `LICENSE.TXT` (MIT, © .NET Foundation and Contributors) + `THIRD-PARTY-NOTICES.TXT` (83,209 B, 47 sections incl. Unicode/ICU/Brotli/MsQuic/mimalloc). No “GPL” string anywhere in that file (grep) |

## Verbatim sources

| File | Bytes | SHA-256 | Section |
|---|---:|---|---|
| `.tools/avalonia/packages/avalonia.angle.windows.natives/2.1.27548.20260419/LICENSE` | 1,675 | 54AFF7276217DF9F6B5181613999D208C9E40D2B1D51BF55217837E6871A4A63 | §2 |
| `.tools/avalonia/packages/communitytoolkit.mvvm/8.4.2/License.md` | 1,158 | 651997EF19DBB9ECB8DD660DBC86444A65AF21F18CFE08DAA69BF201CD5CFDFC | §3.1 |
| `.tools/avalonia/packages/communitytoolkit.mvvm/8.4.2/ThirdPartyNotices.txt` | 8,600 | 7774F8B0AB66BFB47EC154CE24A2D6D574FEBC44A74D940B8A037D1C56756163 | §3.2 |
| `.tools/avalonia/packages/skiasharp/3.119.4/LICENSE.txt` (= HarfBuzzSharp's, hash-equal) | 1,129 | 89101E35A8C66FD4D6DFFC1763259161D35CB564C169714EC227A768C89F2938 | §4.1 |
| `.tools/avalonia/packages/skiasharp.nativeassets.win32/3.119.4/THIRD-PARTY-NOTICES.txt` (= HarfBuzzSharp win32's, hash-equal; reproduced once) | 139,775 | 21504C46C4C58AA64C1055BD2DCBC5F9A136B4B8C412ED3CC6740E22C5B127F5 | §4.2 |
| `.tools/avalonia/packages/microsoft.netcore.app.runtime.win-x64/10.0.16/LICENSE.TXT` | 1,139 | D7A68596AB69B06F51CA278A6545148E4269A9381C26D597C13DF5D88E08CF5B | §7.1 |
| `.tools/avalonia/packages/microsoft.netcore.app.runtime.win-x64/10.0.16/THIRD-PARTY-NOTICES.TXT` | 83,209 | 30223B42688D7BD349B4DCF0008EE14B4F2364A6A7FC504EE2E4276F873C7E20 | §7.2 |

## Resolution of the open checks (2026-12-20)

The three questions left open on 2026-12-19 — GIF options, FreeType terms
and libmicrohttpd inclusion — are resolved below from the exact package
versions, their pinned upstream sources and build flags, and the local
win-x64 binaries in `.tools/avalonia/packages/`. Binary string counts are
corroboration only; the upstream build configuration is the primary
evidence. This review made no legal determination beyond recording what
each licence text says and which code the evidence shows is present.

### Exact-version source pinning

| Package | Version | Upstream source at the pinned commit |
|---|---|---|
| SkiaSharp / SkiaSharp.NativeAssets.Win32 | 3.119.4 | [dotnet/SkiaSharp@f568ac94](https://github.com/dotnet/SkiaSharp/commit/f568ac94dd768ef9a2f593537cfde2dd0d348ef5) (branch `release/3.119.4`, per `.nuspec`); Windows cake script: [native/windows/build.cake](https://github.com/dotnet/SkiaSharp/blob/f568ac94dd768ef9a2f593537cfde2dd0d348ef5/native/windows/build.cake) |
| ↳ Skia itself (SkiaSharp submodule pin) | milestone 119 | [mono/skia@7dbfc07d](https://github.com/mono/skia/tree/7dbfc07dd33181f84e0958afb7ee805c6c769f0b) (the `externals/skia` submodule SHA at the commit above); flags in [gn/skia.gni](https://github.com/mono/skia/blob/7dbfc07dd33181f84e0958afb7ee805c6c769f0b/gn/skia.gni) and [BUILD.gn](https://github.com/mono/skia/blob/7dbfc07dd33181f84e0958afb7ee805c6c769f0b/BUILD.gn); dependency pins in [DEPS](https://github.com/mono/skia/blob/7dbfc07dd33181f84e0958afb7ee805c6c769f0b/DEPS) |
| HarfBuzzSharp (+ `.NativeAssets.Win32`) | 8.3.1.3 | [dotnet/SkiaSharp@2888c73](https://github.com/dotnet/SkiaSharp/commit/2888c737ad016d584c74525e2d35db5097ea8576) (branch `release/3.119.2`, per `.nuspec`); the HarfBuzz C++ tree is the same Skia `third_party/externals/harfbuzz` pin, [harfbuzz@2b3631a](https://github.com/harfbuzz/harfbuzz/tree/2b3631a866b3077d9d675caa4ec9010b342b5a7c), “Old MIT” per [#COPYING](https://github.com/harfbuzz/harfbuzz/blob/2b3631a866b3077d9d675caa4ec9010b342b5a7c/COPYING); Windows build compiles `harfbuzz-subset.cc` via `libHarfBuzzSharp.vcxproj` in the same SkiaSharp commit |
| Avalonia (11 packages) | 12.2.1 | [AvaloniaUI/Avalonia@f82550b9](https://github.com/AvaloniaUI/Avalonia/commit/f82550b9cd828c89a362de308cf57e433b6f147f); upstream licence file is [licence.md](https://github.com/AvaloniaUI/Avalonia/blob/f82550b9cd828c89a362de308cf57e433b6f147f/licence.md) (MIT, © AvaloniaUI OÜ) — no licence file ships inside these nupkgs |
| Avalonia.Angle.Windows.Natives | 2.1.27548.20260419 | [AvaloniaUI/angle@1c898059](https://github.com/AvaloniaUI/angle/tree/1c89805903c1482166356d3b950d474973180e61) (per `.nuspec`); packaged `LICENSE` is §2 above |
| MicroCom.Runtime | 0.11.7 | [kekekeks/MicroCom@cd2fa3c8](https://github.com/kekekeks/MicroCom/blob/cd2fa3c89525fbe7b46bd13f9ec8c77bd829e815/LICENSE) (MIT, © Nikita Tsukanov; no licence file in package) |
| Tmds.DBus.Protocol | 0.94.1 | [tmds/Tmds.DBus@b4a7fed0](https://github.com/tmds/Tmds.DBus/blob/b4a7fed0b878f74cb54f7cca84d2889af4e596ba/COPYING) (MIT-style grant text, © Tom Deseyn et al.; no licence file in package) |
| CommunityToolkit.Mvvm | 8.4.2 | [CommunityToolkit/dotnet@35dfe7b1](https://github.com/CommunityToolkit/dotnet/tree/35dfe7b12da0e64384bfaec7ebc0883196a89f9f) |
| Microsoft.NETCore.App.Runtime.win-x64 | 10.0.16 | [dotnet/dotnet@70751fcf](https://github.com/dotnet/dotnet/tree/70751fcf866e05a69b085a8d9e233b5da81aef80) from the runtime pack manifest. MIT and runtime notices in §7. |

### What the win-x64 SkiaSharp binary actually contains

Windows build (`native/windows/build.cake` at the pinned commit) passes
`target_os='win'`, `skia_enable_fontmgr_win_gdi=false`,
`skia_use_dng_sdk=true`, `skia_use_harfbuzz=false`, `skia_use_icu=false`,
`skia_use_piex=true`, `skia_use_sfntly=false`, bundled (non-system)
expat/libjpeg-turbo/libpng/libwebp/zlib, `skia_enable_skottie=true`, and
Vulkan/Direct3D defaulting to true. Against Skia `gn/skia.gni` defaults
at the pinned commit:

- **GIF — Wuffs, not the tri-licensed decoder.** `skia_use_wuffs=true`;
  BUILD.gn `optional("wuffs")` compiles `SkWuffsCodec.cpp` against
  `//third_party/wuffs`, pinned in DEPS to
  [wuffs-mirror-release-c@e3f919c](https://github.com/google/wuffs-mirror-release-c/tree/e3f919ccfe3ef542cfc983a82146070258fb57f8)
  whose `LICENSE` is Apache-2.0. The local win-x64 `libSkiaSharp.dll`
  (11,628,896 B) contains Wuffs vtables and nine `#gif:` Wuffs error
  strings. The “# gif” MPL 1.1 / GPL 2.0 / LGPL 2.1 block in §4.2 therefore
  describes decoder code outside this binary; DEPS at this pin contains
  no giflib entry.
- **FreeType — not in the Windows build.** `skia_use_freetype` defaults to
  `is_android || is_fuchsia || is_linux || is_wasm` (false on Windows), and
  `typeface_freetype` is enabled only under it. Windows instead uses
  `fontmgr_win` (DirectWrite, `SK_TYPEFACE_FACTORY_DIRECTWRITE`). Local
  binary: zero ASCII hits for `FreeType`, `freetype`, `FT_` or `TT_`. The
  FreeType dual-licence choice (FTL advertising clause vs GPLv2) recorded
  in §4.2 is therefore not engaged by the win-x64 payload. For the record,
  the bundled FreeType `LICENSE.TXT` states the FTL is compatible with
  GPL version 3 but not version 2; any future non-Windows build that does
  include FreeType would need that election recorded before release.
- **libmicrohttpd — not in the library.** Its DEPS entry is commented out
  at this pin. In BUILD.gn, `//third_party/libmicrohttpd` is a dependency
  only of `test_app("skiaserve")` (the dev-server tool under
  `tools/skiaserve/`) inside the `skia_enable_tools` block;
  `skia_enable_tools` defaults to `is_skia_dev_build`. The cake script
  builds only the `libSkiaSharp` target. Local binary: zero hits for
  `microhttpd` or `MHD_`. The LGPL-2.1 text (including its relinking
  conditions) in §4.2 thus describes code outside this payload, and no
  relinking question arises from libmicrohttpd for the Windows build.
- **Also excluded on Windows:** HarfBuzz *inside* Skia
  (`skia_use_harfbuzz=false`; zero `hb_` hits — HarfBuzz ships separately
  as `libHarfBuzzSharp.dll`), ICU (`skia_use_icu=false`), sfntly
  (`skia_use_sfntly=false`), and bundled ANGLE/GLES in Skia
  (`skia_use_angle=false` by default; zero `libGLES` hits). The GLES
  runtime is Avalonia’s separate `av_libglesv2.dll` (§ below).
- **Included on Windows, notices retained in §4.2:** expat (BUILD.gn
  `optional("xml")`, `skia_use_expat`; `XML_` strings present), libpng,
  zlib (“deflate 1.3.0.1” string), libjpeg-turbo (copyright string),
  libwebp, piex (`skia_use_piex=true` overrides Skia’s non-Windows
  default), the DNG SDK (`skia_use_dng_sdk=true`; Adobe strings present —
  its agreement in §4.2 grants distribution/sublicensing and requires
  the notices to be included in human-readable copies and not removed),
  and SPIR-V headers/tools text. `libHarfBuzzSharp.dll` (win-x64,
  1,816,088 B) shows only HarfBuzz strings — no FreeType, microhttpd or
  GIF hits.

### ANGLE — both notices, verified different

The Avalonia package `LICENSE` (§2: “Copyright 2018 The ANGLE Project
Authors”, naming TransGaming/Google/3DLabs) and the ANGLE section of
Skia’s notices (§4.2: “Copyright (C) 2002-2013”, Microsoft portion,
naming Microsoft Corporation additionally) are different texts for
different builds. Both must be preserved in the shipped notices. The
shipped runtime file is Avalonia’s `av_libglesv2.dll` (win-x64,
5,394,096 B; ANGLE/Microsoft strings present). Neither text is copyleft.

### .NET runtime pack (self-contained Windows builds)

Local `THIRD-PARTY-NOTICES.TXT` (10.0.16) contains 47 “License notice for”
sections (Unicode data, ICU, zlib-ng, Brotli, MsQuic, mimalloc, fmtlib,
among others). A grep for `GPL`, `LGPL`, `GNU`, `FreeType` and
`microhttpd` returns no hits (2026-12-20). This is the runtime’s own ICU
(Unicode licence terms), distinct from Skia’s excluded ICU. The self-contained build includes this pack. Recheck the final payload.

### Velopack Windows binaries (1.2.161)

Both NuGet manifests point to the same MIT-licensed
[revision](https://github.com/velopack/velopack/tree/92d6a1c91716729d449034df5c50307dcce39493).
The pinned CLI is a development dependency. Its vendor directory includes
signing, MSI, Linux image and compression utilities. None of those standalone
utilities appeared in the unsigned Windows full package. The vendor directory's
`THIRD_PARTY_NOTICES.md` describes those tools. It does not inventory libraries
linked into the Rust binaries.

The local x64 rehearsal used these inputs from the pinned CLI vendor folder.
Resource stamping and bundling change their hashes in the release.

| Input | SHA-256 |
|---|---|
| setup_x64.exe | `B4BAC7FED188B173D36BAC27F59376DFCAC59C8DB3F830858772B244C2308CAB` |
| stub_x64.exe | `405517CDD4FB8D106ADA4CE1FD834B583B46C3A3E2A9DA12B2D3C4B6D69999B5` |
| update_x64.exe | `ACEFB4A2CB46CC77ED3C2364DB17F8BD2A25E2197CFEAE56CD85E88A7AC21AC5` |

The full package adds `Anchor Up_ExecutionStub.exe`, `Squirrel.exe` and
`sq.version` to the application files and drops `createdump.exe`.
The installer script verifies each retained file and checks the embedded
full package against the standalone one. Verify installed names, hashes
and the uninstall hook in a disposable VM.

Before distribution, reconcile the Windows release build of
[velopack_bins](https://github.com/velopack/velopack/blob/92d6a1c91716729d449034df5c50307dcce39493/src/bins/Cargo.toml)
against the [workspace lock](https://github.com/velopack/velopack/blob/92d6a1c91716729d449034df5c50307dcce39493/Cargo.lock).
The manifest includes image codecs, ZIP, zstd, windows and webview2-com-sys.
Collect applicable license texts, attribution and required source for the
linked dependencies. The workspace includes other platforms, build tools and
tests, so the complete lockfile alone cannot establish the shipped inventory.

### M3 notice review

The 0.9.0 rehearsal included 20 NuGet dependencies plus the .NET 10.0.16
runtime. The package texts match the seven inputs above. The four separate
upstream license texts in sections 1, 5, 6 and 9 match after line ending
normalization. The apphost code matches the template in SDK 10.0.405.

- Section 10 reproduces the [WebView2 SDK license](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.3800.47).
  Velopack Setup and Update use its static loader through webview2-com-sys
  0.39.1. The rehearsal bundled no browser runtime and requested no WebView2
  prerequisite. Recheck the package manifest when changing installer options.
- Section 11 supplements the two ANGLE notices with texts from the
  [Windows build](https://github.com/AvaloniaUI/angle/blob/1c89805903c1482166356d3b950d474973180e61/.github/workflows/build.yml)
  and its [pinned dependencies](https://github.com/AvaloniaUI/angle/blob/1c89805903c1482166356d3b950d474973180e61/DEPS).
  DLL evidence includes Abseil, libc++ and ASTC encoder markers.
- Section 12 groups identical texts from the Rust packages by file name.
  The inventory covers 81 crates observed in the native binaries and
  conservatively includes 120 more potential build inputs. For fs_at 0.2.1
  use the declared author and the standard Apache 2.0 text. Preserve the
  notices for bundled code. This is not an exact linker inventory.
- Both official Velopack release packages match all common NuGet entries
  byte for byte. NuGet adds a signature. Keep official packages unmodified.
  The precise Visual Studio static CRT redistribution basis remains
  unconfirmed. Seek clarification if required before public distribution.
- The Adobe DNG SDK indemnity provision in section 4.2 applies to distribution
  in a commercial product. The separate VM investigation will inform whether
  to replace this dependency. MPL 2.0 does not change Adobe's terms.

### Checks remaining before distribution

- Recheck the **final distribution** against its dependency manifest: only win-x64
  natives present (`libSkiaSharp.dll`, `libHarfBuzzSharp.dll`,
  `av_libglesv2.dll`, runtime-pack files if self-contained), exact
  versions as pinned above, MPL 2.0 `LICENSE.txt`, both ANGLE texts and
  every §4.2/§7 notice for included components retained. `deps.json`
  lists all RIDs; the publish must filter to win-x64. The previews are
  unsuitable for distribution.
- Confirm the upstream release pipeline built with the committed cake
  defaults (`ADDITIONAL_GN_ARGS` is taken from the environment/argument
  by `scripts/cake/shared.cake`); string evidence above corroborates the
  defaults for the questioned components, but the package alone cannot
  prove no extra GN args were passed.
- Publish matching MPL-covered sources and build instructions with Setup.
  Include third-party sources where their own terms require it. The project archive includes the icon and its
  editable SVG under `assets/`, alongside the XAML resources.
- Repeat the runtime-pack check
  against that payload; if a future build targets a non-Windows
  platform, reopen the FreeType FTL/GPL election and the libmicrohttpd
  question for that platform’s build flags.
