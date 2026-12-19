"""Decides which packages a release publishes, checks them, and lays them out for publish.yml to publish.

Usage:
  python3 check_the_release.py <folder of every package, packed> <release folder to create>

A release publishes each package whose version no release has published yet: each whose release tag, <package>/v<version>,
the repository on GitHub doesn't have. A package's version is the one its project file, src/<package>/<package>.csproj,
states.

It refuses, creating nothing, when
- no package has a version that no release has published;
- a package was packed at a version other than the one its project file states;
- a package that uses the internals of another package of this repository, one whose project grants it
  InternalsVisibleTo, depends on it at anything but exactly the version it was built with, [version].
  Directory.Build.targets brackets those versions through NuGet behavior that isn't documented, so this stops a release
  whose packages would accept another version;
- a package is released and a package that uses its internals isn't: the last release of that one requires an earlier
  version, so a consumer of both couldn't take the new one;
- a released package's CHANGELOG.md has no section for its version, "## <version>", which becomes its release notes.

The release folder gets
- packages/: the packages to publish, as the shared feed takes them;
- symbols-and-notes/: their symbol packages; notes/<package>.md, the release notes of each; and release.json, which gives
  for each package the tag, title, files and notes of its GitHub release, their paths relative to a folder that holds
  both packages/ and symbols-and-notes/ merged, as publish.yml downloads them.
"""
import json
import pathlib
import re
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ElementTree
import zipfile

REPOSITORY = pathlib.Path(__file__).resolve().parents[2]


def local_name(element: ElementTree.Element) -> str:
    return element.tag.rsplit("}", 1)[-1]


class Package:
    """A package of this repository, packed: what its .nupkg says, and what its project and changelog say of it."""

    def __init__(self, file: pathlib.Path) -> None:
        self.file = file
        self.symbols_file = file.with_suffix(".snupkg")
        with zipfile.ZipFile(file) as archive:
            nuspec_name = next(it for it in archive.namelist() if it.endswith(".nuspec") and "/" not in it)
            nuspec = ElementTree.fromstring(archive.read(nuspec_name))
        metadata = next(it for it in nuspec if local_name(it) == "metadata")
        self.id = next(it.text or "" for it in metadata if local_name(it) == "id")
        self.version = next(it.text or "" for it in metadata if local_name(it) == "version")
        self.dependencies = {it.get("id", ""): it.get("version", "") for it in metadata.iter() if local_name(it) == "dependency"}
        self.tag = f"{self.id}/v{self.version}"
        self.project_text = (REPOSITORY / "src" / self.id / f"{self.id}.csproj").read_text(encoding="utf-8")

    def stated_version(self) -> str | None:
        match = re.search(r"<Version>([^<]+)</Version>", self.project_text)
        return match[1] if match else None

    def grantees(self) -> set[str]:
        """The assemblies this package's project grants InternalsVisibleTo."""
        return set(re.findall(r'<InternalsVisibleTo Include="([^"]+)"', self.project_text))

    def release_notes(self) -> str | None:
        changelog = (REPOSITORY / "src" / self.id / "CHANGELOG.md").read_text(encoding="utf-8")
        section = re.search(rf"^## {re.escape(self.version)}[ \t]*\r?\n(?P<notes>.*?)(?=^## |\Z)", changelog, re.MULTILINE | re.DOTALL)
        return section["notes"].strip() if section and section["notes"].strip() else None


def released_tags() -> set[str]:
    listing = subprocess.run(["git", "-C", str(REPOSITORY), "ls-remote", "--tags", "origin"], check=True, capture_output=True, text=True).stdout
    return {line.split("\t")[1].removeprefix("refs/tags/").removesuffix("^{}") for line in listing.splitlines()}


def problems_with_the_release(packages: dict[str, Package], released: list[Package]) -> list[str]:
    problems: list[str] = []
    if not released:
        problems.append("No package has a version that no release has published, so there is nothing to release. C-Prepare-Release raises a package's version.")
    for package in packages.values():
        if package.stated_version() != package.version:
            problems.append(f"{package.file.name} is version {package.version}, and src/{package.id}/{package.id}.csproj states {package.stated_version() or 'no version'}.")
        for dependency in (packages[it] for it in package.dependencies if it in packages):
            if package.id in dependency.grantees() and package.dependencies[dependency.id] != f"[{dependency.version}]":
                problems.append(f"{package.id} uses the internals of {dependency.id}, and depends on it at {package.dependencies[dependency.id]}, not exactly [{dependency.version}].")
    for package in released:
        for user_of_its_internals in (packages[it] for it in package.grantees() if it in packages):
            if user_of_its_internals not in released:
                problems.append(f"{package.id} {package.version} is released, and {user_of_its_internals.id}, which uses its internals, isn't: its last release requires an earlier {package.id}. Raise its version too: C-Prepare-Release -Package {package.id} does.")
        if package.release_notes() is None:
            problems.append(f"src/{package.id}/CHANGELOG.md has no section for {package.version}: '## {package.version}', with what changed under it.")
    return problems


def create_the_release(released: list[Package], release_folder: pathlib.Path) -> None:
    packages_folder = release_folder / "packages"
    symbols_and_notes_folder = release_folder / "symbols-and-notes"
    (symbols_and_notes_folder / "notes").mkdir(parents=True)
    packages_folder.mkdir()
    github_releases = []
    for package in released:
        shutil.copy2(package.file, packages_folder)
        shutil.copy2(package.symbols_file, symbols_and_notes_folder)
        notes = f"notes/{package.id}.md"
        (symbols_and_notes_folder / notes).write_text(f"{package.release_notes()}\n", encoding="utf-8")
        github_releases.append({
            "tag": package.tag,
            "title": f"{package.id} {package.version}",
            "prerelease": "-" in package.version,
            "files": [package.file.name, package.symbols_file.name],
            "notes": notes,
        })
    (symbols_and_notes_folder / "release.json").write_text(json.dumps(github_releases, indent=2) + "\n", encoding="utf-8")


def check_and_create_the_release(packed_folder: pathlib.Path, release_folder: pathlib.Path) -> None:
    packages = {it.id: it for it in (Package(file) for file in sorted(packed_folder.glob("*.nupkg")))}
    tags = released_tags()
    released = [it for it in packages.values() if it.tag not in tags]
    problems = problems_with_the_release(packages, released)
    if problems:
        sys.exit("\n".join(problems))
    create_the_release(released, release_folder)
    for package in packages.values():
        print(f"{package.id} {package.version}: {'released now' if package in released else 'released earlier, so left out'}")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    check_and_create_the_release(pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2]))
