"""One release of support notices for clients that require four sets of asset names."""
import json
from pathlib import Path
import re
import sys
import zipfile

SUPPORTED = ("win-x64", "linux-x64", "osx-arm64")
NOTICE = """Intel Mac support ended with v1.10.0. This archive contains no game or installer.
Mac releases now require Apple Silicon. Windows and Linux downloads remain available.

Intel Mac 지원은 v1.10.0에서 종료됐습니다. 이 파일은 안내문이며 게임이나 설치 프로그램이 없습니다.
Mac은 Apple Silicon이 필요합니다. Windows와 Linux용 파일도 릴리스 페이지에서 받을 수 있습니다.
"""


def names(version, platform):
    stem = f"ArcaneCasters-{version}-{platform}"
    return (stem + ".zip", stem + "-update.zip", f"desktop-update-{platform}.json")


def stable(tag):
    return re.fullmatch(r"v?(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)", tag)


def needs_transition(tag, releases):
    if not stable(tag) or tuple(map(int, stable(tag).groups())) <= (1, 10, 0):
        raise ValueError("Expected a stable release after v1.10.0")
    for release in releases:
        previous = release["tag_name"]
        if release["draft"] or release["prerelease"] or not stable(previous):
            continue
        if tuple(map(int, stable(previous).groups())) <= (1, 10, 0):
            continue
        uploaded = {a["name"] for a in release["assets"] if a["state"] == "uploaded"}
        if all(name in uploaded for rid in SUPPORTED for name in names(previous.lstrip("v"), rid)):
            return False
    return True


def write_notices(tag, releases, destination):
    if not needs_transition(tag, releases):
        return
    destination.mkdir()
    version = tag.lstrip("v")
    installer, update, status = names(version, "osx-x64")
    for filename in (installer, update):
        with zipfile.ZipFile(destination / filename, "x") as archive:
            archive.writestr("INTEL-MAC-SUPPORT-ENDED.txt", NOTICE)
    # No download URL or installation metadata. Legacy Intel clients must never
    # install a text notice as a replacement for their game.
    (destination / status).write_text(json.dumps({
        "platform": "osx-x64", "status": "unsupported", "lastSupportedVersion": "1.10.0",
        "message": NOTICE,
    }, ensure_ascii=False) + "\n", encoding="utf-8")


if __name__ == "__main__":
    write_notices(sys.argv[1], [json.loads(line) for line in sys.stdin], Path(sys.argv[2]))
