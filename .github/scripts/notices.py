"""Prints the license notices of everything inside the published app. Run it after dotnet publish.

The list comes from the restore result, so a new or updated package is in it without an edit here.
"""

import json
import re
import sys
from pathlib import Path

NOTICE_FILE = re.compile(r"(licen[cs]e|third-party-notices|notice)[^/]*\.(txt|md)", re.IGNORECASE)

sys.stdout.reconfigure(encoding="utf-8", newline="\n")
assets = json.loads(Path("src/Terminal/obj/project.assets.json").read_text(encoding="utf-8"))
cache = Path(next(iter(assets["packageFolders"])))
target = next(value for name, value in assets["targets"].items() if "/" in name)  # the one for this system

packages = [
    name
    for name, entry in target.items()
    if entry["type"] == "package"
    # A package that only pulls in others, or is part of .NET itself, ships an empty "_._" file.
    and any(not file.endswith("_._") for kind in ("runtime", "native") for file in entry.get(kind, {}))
]
# The .NET runtime is inside the app too, but it is a download of the build and not a package of the project.
for framework in assets["project"]["frameworks"].values():
    for item in framework.get("downloadDependencies", []):
        if item["name"].startswith("Microsoft.NETCore.App.Runtime."):
            packages.append(f"{item['name']}/{item['version'].strip('[]').split(',')[0]}")
assert any(name.startswith("Microsoft.NETCore.App.Runtime.") for name in packages), "the .NET runtime is not listed"

print("Haze Sensors contains these components, unmodified:\n")
texts = []
for package in packages:
    folder = cache / package.lower()
    nuspec = next(folder.glob("*.nuspec")).read_text(encoding="utf-8-sig")
    license = re.search(r"<license [^>]*>([^<]+)<", nuspec) or re.search(r"<licenseUrl>([^<]+)<", nuspec)
    repository = re.search(r"<repository [^>]*>", nuspec)
    source = dict(re.findall(r'(\w+)="([^"]*)"', repository[0])) if repository else {}
    link = source.get("url") or (re.search(r"<projectUrl>([^<]+)<", nuspec) or [""] * 2)[1]
    commit = f" at {source['commit']}" if source.get("commit") else ""
    print(f"{package}\n  License: {license[1] if license else 'see its source'}\n  Source:  {link}{commit}")
    texts += [(package, file) for file in sorted(folder.iterdir()) if NOTICE_FILE.fullmatch(file.name)]
print("\nMPL-2.0: https://www.mozilla.org/MPL/2.0/\nMIT: https://licenses.nuget.org/MIT")
for package, file in texts:
    print(f"\n{'=' * 80}\n{package}: {file.name}\n{'=' * 80}\n")
    print(file.read_text(encoding="utf-8-sig", errors="replace").strip())
