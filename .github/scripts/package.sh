#!/bin/sh
# Builds the download for the system it runs on into out/assets, and takes one measurement with it. The Mac download is
# for Apple chips: an Intel Mac builds it but cannot run it, so there only its chip and its signature are checked.
set -eu
rm -rf out/release out/assets
mkdir -p out/assets
case "$(uname -s)" in
    Darwin) system=Mac python=python3 ;;
    *) system=Windows python=python ;;
esac
dotnet publish src/Terminal/Terminal.csproj -c Release "-p:PublishProfile=$system" -o out/release
"$python" .github/scripts/notices.py > out/release/THIRD-PARTY-NOTICES.txt
if [ "$system" = Mac ] && [ "$(uname -m)" != arm64 ]; then
    test "$(lipo -archs out/release/HazeSensors)" = arm64
    codesign --verify --strict out/release/HazeSensors
    echo "Built for Apple chips. No measurement: this Mac has an Intel chip."
else
    ./out/release/HazeSensors --once
fi
if [ "$system" = Mac ]; then
    # An archive keeps the file executable. The folder keeps the license files out of the user's own folder.
    mkdir -p out/haze-sensors
    cp out/release/HazeSensors out/release/THIRD-PARTY-NOTICES.txt LICENSE out/haze-sensors/
    tar -czf out/assets/HazeSensors-mac.tar.gz -C out haze-sensors
else
    cp out/release/HazeSensors.exe out/assets/
    cp out/release/THIRD-PARTY-NOTICES.txt out/assets/THIRD-PARTY-NOTICES-Windows.txt
    # The library package is built here, not on a developer's machine, so its hash in SHA256SUMS.txt names this commit.
    dotnet pack src/Haze.Sensors/Haze.Sensors.csproj -c Release -p:ContinuousIntegrationBuild=true -o out/assets
fi
