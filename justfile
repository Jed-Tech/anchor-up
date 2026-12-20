set windows-shell := ["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command"]

default:
    @just --list

# Build Release, or use "just build debug" for Debug.
build $configuration="release":
    @& ./avalonia/tools/LocalApp.ps1 build $env:configuration; exit $LASTEXITCODE

# Launch the existing build with fresh settings. Use "just run debug" for Debug.
run $configuration="release":
    @& ./avalonia/tools/LocalApp.ps1 run $env:configuration; exit $LASTEXITCODE

# Display the application version.
version:
    @& ./avalonia/tools/Version.ps1

# Bump the patch version locally.
patch:
    @& ./avalonia/tools/Version.ps1 patch

# Bump the minor version locally.
minor:
    @& ./avalonia/tools/Version.ps1 minor

# Bump the major version locally.
major:
    @& ./avalonia/tools/Version.ps1 major

# Rehearse locally with "just release dry-run", or dispatch a Windows candidate with "just release".
release $mode="dispatch":
    @& ./avalonia/tools/Release.ps1 -Mode $env:mode
