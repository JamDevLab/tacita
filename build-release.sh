#!/bin/bash
# Build script for Tacita - creates both installer and portable releases
# Run from repo root: ./build-release.sh

set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# Single source of truth for the version: <Version> in the App project (or pass it as $1).
VERSION="${1:-$(sed -n 's|.*<Version>\(.*\)</Version>.*|\1|p' "${REPO_ROOT}/src/Tacita.App/Tacita.App.csproj" | head -1)}"
# Prefer the repo-local SDK (.tools/dotnet), fall back to the one on PATH (CI).
if [ -x "${REPO_ROOT}/.tools/dotnet/dotnet" ]; then
    DOTNET="${REPO_ROOT}/.tools/dotnet/dotnet"
else
    DOTNET="$(command -v dotnet)"
fi

echo "=== Building Tacita v${VERSION} ==="

# Clean previous builds
echo "Cleaning..."
rm -rf "${REPO_ROOT}/publish"
rm -rf "${REPO_ROOT}/dist"
mkdir -p "${REPO_ROOT}/dist"

# Build framework-dependent (portable) for Windows
echo "Building framework-dependent (portable)..."
"${DOTNET}" publish "${REPO_ROOT}/src/Tacita.App/Tacita.App.csproj" \
    -c Release \
    -o "${REPO_ROOT}/publish" \
    --self-contained false \
    -r win-x64 \
    /p:Version="${VERSION}" \
    /p:PublishTrimmed=false \
    /p:DebugType=None \
    /p:DebugSymbols=false

# Create portable zip
echo "Creating portable zip..."
cd "${REPO_ROOT}/publish"
cp "${REPO_ROOT}/LICENSE" "${REPO_ROOT}/NOTICE" "${REPO_ROOT}/THIRD-PARTY-NOTICES.md" .
zip -r "../dist/Tacita-${VERSION}-portable-win-x64.zip" . -x "*.pdb"
cd "${REPO_ROOT}"

# Framework-dependent single file (~1.3 MB, needs .NET 8 Desktop Runtime)
echo "Building framework-dependent single file..."
"${DOTNET}" publish "${REPO_ROOT}/src/Tacita.App/Tacita.App.csproj" \
    -c Release \
    -o "${REPO_ROOT}/publish-single" \
    --self-contained false \
    -r win-x64 \
    -p:PublishSingleFile=true \
    /p:Version="${VERSION}" \
    /p:PublishTrimmed=false \
    /p:DebugType=None \
    /p:DebugSymbols=false
cp "${REPO_ROOT}/publish-single/Tacita.exe" "${REPO_ROOT}/dist/Tacita-${VERSION}-single-fd.exe"
rm -rf "${REPO_ROOT}/publish-single"

# Self-contained single file (~66 MB, no runtime needed)
echo "Building self-contained single file..."
"${DOTNET}" publish "${REPO_ROOT}/src/Tacita.App/Tacita.App.csproj" \
    -c Release \
    -o "${REPO_ROOT}/publish-single-sc" \
    --self-contained true \
    -r win-x64 \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -p:EnableCompressionInSingleFile=true \
    /p:Version="${VERSION}" \
    /p:PublishTrimmed=false \
    /p:DebugType=None \
    /p:DebugSymbols=false
cp "${REPO_ROOT}/publish-single-sc/Tacita.exe" "${REPO_ROOT}/dist/Tacita-${VERSION}-single-sc.exe"
rm -rf "${REPO_ROOT}/publish-single-sc"

# Build self-contained for installer
echo "Building self-contained for installer..."
"${DOTNET}" publish "${REPO_ROOT}/src/Tacita.App/Tacita.App.csproj" \
    -c Release \
    -o "${REPO_ROOT}/publish-sc" \
    --self-contained true \
    -r win-x64 \
    /p:Version="${VERSION}" \
    /p:PublishTrimmed=false \
    /p:DebugType=None \
    /p:DebugSymbols=false

# Copy self-contained files to publish for installer
echo "Preparing installer files..."
rm -rf "${REPO_ROOT}/publish"
mkdir -p "${REPO_ROOT}/publish"
cp -r "${REPO_ROOT}/publish-sc/"* "${REPO_ROOT}/publish/"

# Copy the licence texts
cp "${REPO_ROOT}/LICENSE" "${REPO_ROOT}/NOTICE" "${REPO_ROOT}/THIRD-PARTY-NOTICES.md" "${REPO_ROOT}/publish/"

# Build NSIS installer (self-contained, ~62 MB)
echo "Building NSIS installer (self-contained)..."
if command -v makensis &> /dev/null; then
    (cd "${REPO_ROOT}/installer" && makensis -DAPP_VERSION="${VERSION}" tacita.nsi)
elif command -v wine &> /dev/null && [ -f "/mnt/c/Program Files (x86)/NSIS/makensis.exe" ]; then
    (cd "${REPO_ROOT}/installer" && wine "/mnt/c/Program Files (x86)/NSIS/makensis.exe" -DAPP_VERSION="${VERSION}" tacita.nsi)
else
    echo "WARNING: NSIS not found. Installer not built."
    echo "To build installer on Windows: makensis installer/tacita.nsi"
    echo "Or on Linux with wine: wine 'C:\\Program Files (x86)\\NSIS\\makensis.exe' installer/tacita.nsi"
fi

# Build framework-dependent for installer (~10-15 MB, needs .NET 8)
echo "Building framework-dependent for installer..."
"${DOTNET}" publish "${REPO_ROOT}/src/Tacita.App/Tacita.App.csproj" \
    -c Release \
    -o "${REPO_ROOT}/publish-fd" \
    --self-contained false \
    -r win-x64 \
    /p:Version="${VERSION}" \
    /p:PublishTrimmed=false \
    /p:DebugType=None \
    /p:DebugSymbols=false

echo "Preparing framework-dependent installer files..."
rm -rf "${REPO_ROOT}/publish"
mkdir -p "${REPO_ROOT}/publish"
cp -r "${REPO_ROOT}/publish-fd/"* "${REPO_ROOT}/publish/"
cp "${REPO_ROOT}/LICENSE" "${REPO_ROOT}/NOTICE" "${REPO_ROOT}/THIRD-PARTY-NOTICES.md" "${REPO_ROOT}/publish/"

# Build NSIS installer (framework-dependent)
echo "Building NSIS installer (framework-dependent)..."
if command -v makensis &> /dev/null; then
    (cd "${REPO_ROOT}/installer" && makensis -DAPP_FD=1 -DAPP_VERSION="${VERSION}" tacita.nsi)
elif command -v wine &> /dev/null && [ -f "/mnt/c/Program Files (x86)/NSIS/makensis.exe" ]; then
    (cd "${REPO_ROOT}/installer" && wine "/mnt/c/Program Files (x86)/NSIS/makensis.exe" -DAPP_FD=1 -DAPP_VERSION="${VERSION}" tacita.nsi)
else
    echo "WARNING: NSIS not found. Framework-dependent installer not built."
fi

# Cleanup
rm -rf "${REPO_ROOT}/publish-sc"
rm -rf "${REPO_ROOT}/publish-fd"

# SHA256SUMS.txt covers every release file, so downloads can be verified with
# `sha256sum -c SHA256SUMS.txt`.
(cd "${REPO_ROOT}/dist" && sha256sum Tacita-* > SHA256SUMS.txt)

# Release notes with the download table. Sizes are measured, so they never go stale.
size_of() {
    local bytes
    bytes=$(stat -c%s "${REPO_ROOT}/dist/$1")
    if [ "${bytes}" -ge 1048576 ]; then
        awk -v b="${bytes}" 'BEGIN { printf "%.0f MB", b / 1048576 }'
    else
        awk -v b="${bytes}" 'BEGIN { printf "%.0f KB", b / 1024 }'
    fi
}

row() { # file, type, needs .NET 8?, pick it if
    printf '| `%s` | %s | %s | %s | %s |\n' "$1" "$(size_of "$1")" "$2" "$3" "$4"
}

{
    cat <<'TEXT'
## Which file do I download?

TEXT
    echo "Not sure? Take **Tacita-Setup-${VERSION}-sc.exe**. It installs everything it needs and works on any Windows 10/11 PC."
    echo
    echo '| File | Size | Type | Needs .NET 8 Desktop Runtime? | Pick it if |'
    echo '|------|------|------|-------------------------------|------------|'
    row "Tacita-Setup-${VERSION}-sc.exe" "Installer" "No" "You want it to just work (**recommended**)"
    row "Tacita-Setup-${VERSION}-fd.exe" "Small installer" "Yes, the installer offers to download and install it" "You already have .NET 8 or want the smallest download"
    row "Tacita-${VERSION}-single-sc.exe" "Single file, no install" "No" "You want one portable file, for example on a USB stick"
    row "Tacita-${VERSION}-single-fd.exe" "Single file, no install" "Yes" "Portable and small, and .NET 8 is installed"
    row "Tacita-${VERSION}-portable-win-x64.zip" "Zip, extract and run" "Yes" "You prefer a folder over a single file"
    cat <<'TEXT'

**fd** = framework-dependent (small, needs the .NET 8 Desktop Runtime). **sc** = self-contained (bigger, brings its own runtime).

All files contain the same program and version. Installers add a Start menu entry and an uninstaller; the portable files leave nothing behind except the settings in `%APPDATA%\Tacita`.

**Verify your download:** compare the SHA-256 of the file with `SHA256SUMS.txt`, with `sha256sum -c SHA256SUMS.txt` (Linux/macOS) or `Get-FileHash <file>` (PowerShell).

The program is not code-signed, so Windows SmartScreen may warn on first start: choose "More info", then "Run anyway".
TEXT
} > "${REPO_ROOT}/dist/RELEASE_NOTES.md"
echo "Checksums:          dist/SHA256SUMS.txt"
echo "Release notes:      dist/RELEASE_NOTES.md"

echo ""
echo "=== Build complete ==="
echo "Portable:           dist/Tacita-${VERSION}-portable-win-x64.zip"
echo "Single-file (FD):   dist/Tacita-${VERSION}-single-fd.exe"
echo "Single-file (SC):   dist/Tacita-${VERSION}-single-sc.exe"
echo "Installer (FD):     dist/Tacita-Setup-${VERSION}-fd.exe  (needs .NET 8)"
echo "Installer (SC):     dist/Tacita-Setup-${VERSION}-sc.exe  (self-contained)"
ls -lh "${REPO_ROOT}/dist/"