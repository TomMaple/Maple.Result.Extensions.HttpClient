#!/usr/bin/env python3
"""Checks that the package to publish has the same files as the package that was tested.

Usage:
  package_contents.py write <packages-dir> <file>
  package_contents.py compare <packages-dir> <file>

*Publish* builds the package twice, on two machines: the job `test` runs the tests, with all their packages, and the job
`pack` builds the package that is published, without them. `test` writes the SHA-256 of every file in its own .nupkg and
.snupkg to <file> (JSON), and `publish` compares the packages of `pack` with it. The packages themselves differ, as an
archive has the dates of its files.

The job `publish` can publish, so it reads only this list from the machine of the tests, never an archive, and prints no
text of the list as it is.
"""

import hashlib
import json
import os
import sys
import zipfile


def contents(packages_dir):
    """Returns {package name: {file name: sha256}} of the packages in the folder."""
    result = {}
    for name in sorted(os.listdir(packages_dir)):
        if not name.endswith((".nupkg", ".snupkg")):
            continue
        with zipfile.ZipFile(os.path.join(packages_dir, name)) as package:
            entries = package.namelist()
            if len(entries) != len(set(entries)):
                raise ValueError(f"{name} has two files with the same name.")
            result[name] = {entry: hashlib.sha256(package.read(entry)).hexdigest() for entry in sorted(entries)}
    if not any(name.endswith(".nupkg") for name in result):
        raise ValueError(f"No .nupkg in {packages_dir}.")
    return result


def differences(published, tested):
    """Returns a line for each package or file that is not the same in both."""
    if not isinstance(tested, dict) or not all(isinstance(files, dict) for files in tested.values()):
        return ["the list of the tested package is not valid"]
    lines = []
    for package in sorted(published.keys() | tested.keys()):
        if package not in tested or package not in published:
            lines.append(f"{package!a}: only in the {'published' if package in published else 'tested'} build")
            continue
        ours, theirs = published[package], tested[package]
        for file in sorted(ours.keys() | theirs.keys()):
            if file not in theirs or file not in ours:
                lines.append(f"{package!a}, {file!a}: only in the {'published' if file in ours else 'tested'} build")
            elif ours[file] != theirs[file]:
                lines.append(f"{package!a}, {file!a}: different content")
    return lines


def main(args):
    if len(args) != 3 or args[0] not in ("write", "compare"):
        sys.exit(__doc__)
    command, packages_dir, path = args

    try:
        packages = contents(packages_dir)
    except ValueError as error:
        sys.exit(f"::error::{error}")

    if command == "write":
        with open(path, "w", encoding="utf-8") as file:
            json.dump(packages, file, indent=2)
        return

    try:
        with open(path, encoding="utf-8") as file:
            tested = json.load(file)
    except ValueError:
        tested = None

    lines = differences(packages, tested)
    if lines:
        print("\n".join(lines), file=sys.stderr)
        sys.exit("::error::The package to publish is not the one that was tested (see the lines above). When nothing is "
                 "published yet, 'Re-run all jobs' builds both again (e.g., the jobs got different .NET SDK versions).")

    print(f"The same {sum(map(len, packages.values()))} files in {', '.join(packages)} as in the tested build.")


if __name__ == "__main__":
    main(sys.argv[1:])
