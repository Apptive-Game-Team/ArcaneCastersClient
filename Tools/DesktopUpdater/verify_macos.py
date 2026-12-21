"""Check the SHA-256 CodeDirectory of thin arm64 ad-hoc builds on Linux.

This is an integrity check, not a trust decision. Apple's native codesign
check runs independently in the macOS smoke workflow.
"""
from hashlib import sha256
from pathlib import Path
from struct import unpack_from
import sys


def require(valid, message):
    if not valid:
        raise ValueError(message)


def verify(binary, contents=None):
    data = memoryview(binary)
    magic, cpu = unpack_from("<II", data)
    require((magic, cpu) == (0xFEEDFACF, 0x0100000C), "Expected a thin ARM64 executable")
    count, commands_size = unpack_from("<II", data, 16)
    pos = 32
    signatures = []
    for _ in range(count):
        cmd, size = unpack_from("<II", data, pos)
        require(size >= 8 and pos + size <= 32 + commands_size, "Invalid Mach-O load command")
        if cmd == 0x1D:  # LC_CODE_SIGNATURE
            signatures.append(unpack_from("<II", data, pos + 8))
        pos += size
    require(pos == 32 + commands_size and len(signatures) == 1, "Expected one signature")
    start, length = signatures[0]
    require(pos <= start and start + length <= len(data), "Truncated signature")
    blob = data[start:start + length]
    magic, total, count = unpack_from(">III", blob)
    require(magic == 0xFADE0CC0 and 12 + 8 * count <= total <= length, "Invalid signature container")
    slots = dict(unpack_from(">II", blob, 12 + i * 8) for i in range(count))
    directory = blob[slots[0]:total]
    magic, size, _, flags, hashes, _, special, pages, limit = unpack_from(">9I", directory)
    width, kind, _, shift = unpack_from(">4B", directory, 36)
    require(magic == 0xFADE0C02 and flags & 2, "Expected an ad-hoc CodeDirectory")
    require((width, kind) == (32, 2) and 0 < shift <= 20, "Expected paged SHA-256")
    page = 1 << shift
    require(limit == start and pages == (limit + page - 1) // page, "Incomplete code coverage")
    require(hashes - special * width >= 44 and hashes + pages * width <= size <= len(directory),
            "Invalid hash table")

    def check(index, payload):
        offset = hashes + index * width
        require(sha256(payload).digest() == directory[offset:offset + width], f"Hash mismatch at slot {index}")

    for i in range(pages):
        check(i, data[i * page:min((i + 1) * page, limit)])
    if contents is not None:
        require(special >= 3, "Missing app resource seals")
        check(-1, (contents / "Info.plist").read_bytes())
        check(-3, (contents / "_CodeSignature/CodeResources").read_bytes())


if __name__ == "__main__":
    path = Path(sys.argv[1])
    verify(path.read_bytes(), path.parent.parent if path.parent.name == "MacOS" else None)
    print("Verified ad-hoc code hashes:", path)
