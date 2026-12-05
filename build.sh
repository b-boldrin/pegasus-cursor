#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "$0")" && pwd)"
output="$root/artifacts/linux-x64"

rm -rf "$output"

dotnet publish "$root/src/PegasusCursor.Linux/PegasusCursor.Linux.csproj" \
  -c Release \
  -r linux-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  -p:DebugType=None \
  -p:DebugSymbols=false \
  -o "$output"

chmod +x "$output/PegasusCursor"
echo "Pronto: $output/PegasusCursor"
