#!/bin/sh
# Builds the download for the system it runs on into out/assets, and takes one measurement with it.
set -eu
rm -rf out/release out/assets
mkdir -p out/assets
case "$(uname -s)" in
    Darwin) system=Mac python=python3 ;;
    *) system=Windows python=python ;;
esac
dotnet publish src/Terminal/Terminal.csproj -c Release "-p:PublishProfile=$system" -o out/release
"$python" .github/scripts/notices.py > out/release/THIRD-PARTY-NOTICES.txt
./out/release/HazeSensors --once
if [ "$system" = Mac ]; then
    # An archive keeps the file executable. The folder keeps the license files out of the user's own folder.
    mkdir -p out/haze-sensors
    cp out/release/HazeSensors out/release/THIRD-PARTY-NOTICES.txt LICENSE out/haze-sensors/
    tar -czf out/assets/HazeSensors-mac.tar.gz -C out haze-sensors
else
    cp out/release/HazeSensors.exe out/assets/
    cp out/release/THIRD-PARTY-NOTICES.txt out/assets/THIRD-PARTY-NOTICES-Windows.txt
fi
