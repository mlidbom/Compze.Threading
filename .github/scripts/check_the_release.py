"""Checks a packed release of one release family before publish.yml publishes it, and writes its release notes.

Usage:
  python3 check_the_release.py packages <tag>: prints the packages of the tag's family, one per line, for publish.yml to pack.
  python3 check_the_release.py check <tag> <folder of the packed packages> <release notes file to write>

The tag is <family>/v<version>, as Compze.Threading/v0.31.0. ReleaseFamilies.props says which packages each family holds
and its version.

- The tag's family exists, and its version is the one ReleaseFamilies.props gives it.
- One package for each of the family's packages, each at the version, and nothing else.
- A package that uses the internals of another package of this repository, one whose project grants it InternalsVisibleTo,
  depends on it at exactly the version it was built with, [version]. Directory.Build.targets brackets those versions through
  NuGet behavior that isn't documented, so this stops a release whose packages would accept another version.
- Every dependency on a package of another family of this repository names a version that nuget.org or the shared feed
  serves: a family releases against the other families' releases, never against their unreleased source.
- Each package's CHANGELOG.md has a section for the version, "## <version>". Together they become the release notes.
"""
import json
import pathlib
import re
import sys
import urllib.error
import urllib.request
import xml.etree.ElementTree as ElementTree
import zipfile

REPOSITORY = pathlib.Path(__file__).resolve().parents[2]
FEEDS = ["https://api.nuget.org/v3-flatcontainer/", "https://nuget.deskmancer.com/flatcontainer/"]


class ReleaseFamilies:
    """The families ReleaseFamilies.props declares: each family's packages, and its version."""

    def __init__(self) -> None:
        text = (REPOSITORY / "ReleaseFamilies.props").read_text(encoding="utf-8")
        self.packages: dict[str, list[str]] = {}
        for condition, family in re.findall(r'<ReleaseFamily Condition="([^"]*)">([^<]+)</ReleaseFamily>', text):
            self.packages[family] = re.findall(r"'\$\(MSBuildProjectName\)' == '([^']+)'", condition)
        self.versions = dict(re.findall(r"""<Version Condition="'\$\(ReleaseFamily\)' == '([^']+)'">([^<]+)</Version>""", text))
        if set(self.packages) != set(self.versions):
            sys.exit(f"ReleaseFamilies.props names the families {sorted(self.packages)}, and gives versions to {sorted(self.versions)}.")

    def family_of(self, package_id: str) -> str | None:
        return next((family for family, packages in self.packages.items() if package_id in packages), None)


def project_file_of(package_id: str) -> pathlib.Path:
    return REPOSITORY / "src" / package_id / f"{package_id}.csproj"


def grantees_of(package_id: str) -> set[str]:
    return set(re.findall(r'<InternalsVisibleTo Include="([^"]+)"', project_file_of(package_id).read_text(encoding="utf-8")))


def local_name(element: ElementTree.Element) -> str:
    return element.tag.rsplit("}", 1)[-1]


def metadata_of(package: pathlib.Path) -> ElementTree.Element:
    with zipfile.ZipFile(package) as archive:
        name = next(it for it in archive.namelist() if it.endswith(".nuspec") and "/" not in it)
        nuspec = ElementTree.fromstring(archive.read(name))
    return next(it for it in nuspec if local_name(it) == "metadata")


def text_of(metadata: ElementTree.Element, name: str) -> str:
    return next(it.text or "" for it in metadata if local_name(it) == name)


def is_served(package_id: str, version: str) -> bool:
    for feed in FEEDS:
        try:
            with urllib.request.urlopen(f"{feed}{package_id.lower()}/index.json", timeout=60) as response:
                if version.lower() in json.load(response)["versions"]:
                    return True
        except urllib.error.HTTPError as error:
            if error.code != 404:
                raise
    return False


def problems_with_the_packages(families: ReleaseFamilies, family: str, version: str, folder: pathlib.Path) -> list[str]:
    problems: list[str] = []
    packed: list[str] = []
    for package in sorted(folder.glob("*.nupkg")):
        metadata = metadata_of(package)
        package_id, package_version = text_of(metadata, "id"), text_of(metadata, "version")
        packed.append(package_id)
        if package_version != version:
            problems.append(f"{package.name} is version {package_version}, not {version}.")
        for dependency in (it for it in metadata.iter() if local_name(it) == "dependency"):
            dependency_id, dependency_version = dependency.get("id", ""), dependency.get("version", "")
            dependency_family = families.family_of(dependency_id)
            if dependency_family is None:
                continue
            if package_id in grantees_of(dependency_id):
                required_version = f"[{families.versions[dependency_family]}]"
                if dependency_version != required_version:
                    problems.append(f"{package_id} uses the internals of {dependency_id}, and depends on it at {dependency_version}, not exactly {required_version}.")
            if dependency_family != family and not is_served(dependency_id, dependency_version.strip("[]")):
                problems.append(f"{package_id} depends on {dependency_id} {dependency_version}, which neither nuget.org nor the shared feed serves: release the {dependency_family} family first.")
    if sorted(packed) != sorted(families.packages[family]):
        problems.append(f"Packed {sorted(packed)}; the family {family} is {sorted(families.packages[family])}.")
    return problems


def release_notes(families: ReleaseFamilies, family: str, version: str) -> str:
    sections: list[str] = []
    for package_id in families.packages[family]:
        changelog = (REPOSITORY / "src" / package_id / "CHANGELOG.md").read_text(encoding="utf-8")
        section = re.search(rf"^## {re.escape(version)}[ \t]*\r?\n(?P<notes>.*?)(?=^## |\Z)", changelog, re.MULTILINE | re.DOTALL)
        if section is None or not section["notes"].strip():
            sys.exit(f"src/{package_id}/CHANGELOG.md has no section for {version}: '## {version}', with what changed under it.")
        sections.append(section["notes"].strip() if len(families.packages[family]) == 1 else f"## {package_id}\n\n{section['notes'].strip()}")
    return "\n\n".join(sections) + "\n"


def family_and_version_of(families: ReleaseFamilies, tag: str) -> tuple[str, str]:
    match = re.fullmatch(r"(?P<family>[^/]+)/v(?P<version>.+)", tag)
    if match is None or match["family"] not in families.packages:
        sys.exit(f"The tag {tag} names no release family: it is <family>/v<version>, the family one of {sorted(families.packages)}.")
    family, version = match["family"], match["version"]
    if families.versions[family] != version:
        sys.exit(f"The tag {tag} names version {version}, and ReleaseFamilies.props gives {family} {families.versions[family]}.")
    return family, version


def check(tag: str, folder: pathlib.Path, notes_file: pathlib.Path) -> None:
    families = ReleaseFamilies()
    family, version = family_and_version_of(families, tag)
    problems = problems_with_the_packages(families, family, version, folder)
    if problems:
        sys.exit("\n".join(problems))
    notes_file.write_text(release_notes(families, family, version), encoding="utf-8")
    print(f"{family} {version}: {len(families.packages[family])} packages, their dependencies on this repository's packages as they must be.")


def print_packages(tag: str) -> None:
    families = ReleaseFamilies()
    family, _ = family_and_version_of(families, tag)
    print("\n".join(families.packages[family]))


if __name__ == "__main__":
    if len(sys.argv) == 3 and sys.argv[1] == "packages":
        print_packages(sys.argv[2])
    elif len(sys.argv) == 5 and sys.argv[1] == "check":
        check(sys.argv[2], pathlib.Path(sys.argv[3]), pathlib.Path(sys.argv[4]))
    else:
        sys.exit(__doc__)
