"""Offline Android APK checks for CI (no SDK, adb, or third-party packages needed)."""
import argparse
import json
import struct
import sys
import zipfile
from pathlib import Path

PAGE = 16384
ANDROID = "{http://schemas.android.com/apk/res/android}"


def u16(b, o): return struct.unpack_from("<H", b, o)[0]
def u32(b, o): return struct.unpack_from("<I", b, o)[0]


def string_pool(b, start, header_size, size):
    count, _, flags, strings_start, _ = struct.unpack_from("<5I", b, start + 8)
    data_start = start + strings_start
    utf8 = bool(flags & 0x100)

    def length(offset, short=False):
        if short:
            val = u16(b, offset)
            return (((val & 0x7fff) << 16) | u16(b, offset + 2), offset + 4) if val & 0x8000 else (val, offset + 2)
        val = b[offset]
        return (((val & 0x7f) << 8) | b[offset + 1], offset + 2) if val & 0x80 else (val, offset + 1)

    result = []
    for i in range(count):
        pos = data_start + u32(b, start + header_size + i * 4)
        if utf8:
            _, pos = length(pos)
            n, pos = length(pos)
            result.append(b[pos:pos+n].decode("utf-8"))
        else:
            n, pos = length(pos, True)
            result.append(b[pos:pos+2*n].decode("utf-16-le"))
    return result


def manifest_info(b):
    """Return package, Android min/target SDK from Android binary or plaintext XML."""
    if b.lstrip().startswith(b"<"):
        import xml.etree.ElementTree as ET
        root = ET.fromstring(b)
        uses = root.find("uses-sdk")
        return {"package": root.get("package"), "min": int(uses.get(ANDROID + "minSdkVersion")), "target": int(uses.get(ANDROID + "targetSdkVersion"))}
    if len(b) < 8 or u16(b,0) != 0x0003:
        raise ValueError("Not Android binary XML")
    pos = u16(b, 2)
    end = min(len(b), u32(b,4))
    strings = []
    info = {}
    while pos + 8 <= end:
        kind, header_size, size = struct.unpack_from("<HHI", b, pos)
        if size < header_size or header_size < 8 or pos + size > end:
            raise ValueError(f"Invalid XML chunk at {pos}")
        if kind == 0x0001:
            strings = string_pool(b, pos, header_size, size)
        elif kind == 0x0102:
            x = pos + header_size
            _, name_ix, attr_start, attr_size, count = struct.unpack_from("<IIHHH", b, x)
            name = strings[name_ix]
            attrs = {}
            if attr_size < 20 and count:
                raise ValueError("Invalid XML attribute size")
            for j in range(count):
                a = x + attr_start + attr_size*j
                _, key_ix, raw_ix = struct.unpack_from("<III", b, a)
                value_type, data = b[a+15], u32(b,a+16)
                if raw_ix != 0xffffffff:
                    value = strings[raw_ix]
                elif value_type == 0x03:
                    value = strings[data]
                else:
                    value = data
                attrs[strings[key_ix]] = value
            if name == "manifest":
                info["package"] = attrs.get("package")
            elif name == "uses-sdk":
                info["min"] = int(attrs["minSdkVersion"])
                info["target"] = int(attrs["targetSdkVersion"])
        pos += size
    if not all(k in info for k in ("package", "min", "target")):
        raise ValueError(f"Manifest metadata unavailable: {info}")
    return info


def elf_16k(b):
    if b[:4] != b"\x7fELF" or b[4:6] != b"\x02\x01":
        return False
    offset = struct.unpack_from("<Q", b, 32)[0]
    entsz, count = struct.unpack_from("<HH", b, 54)
    if entsz < 56 or count <= 0 or offset + entsz*count > len(b):
        return False
    loads = []
    for i in range(count):
        fields = struct.unpack_from("<II6Q", b, offset + i*entsz)
        typ, _, off, vaddr, _, _, _, align = fields
        if typ == 1:  # PT_LOAD
            loads.append(align >= PAGE and (off-vaddr) % PAGE == 0)
    return bool(loads) and all(loads)


def zip_data_offset(f, item):
    f.seek(item.header_offset)
    header = f.read(30)
    if len(header) != 30 or header[:4] != b"PK\x03\x04":
        raise ValueError("Invalid ZIP local header")
    n, extra = struct.unpack_from("<HH", header, 26)
    return item.header_offset + 30 + n + extra


def verify(apk, target, package, strict_page_size):
    with zipfile.ZipFile(apk) as archive, open(apk, "rb") as raw:
        info = manifest_info(archive.read("AndroidManifest.xml"))
        errors = []
        if info["package"] != package:
            errors.append(f"Unexpected package: {info['package']}")
        if info["target"] < target:
            errors.append(f"Target SDK {info['target']} < {target}")
        natives = [x for x in archive.infolist() if x.filename.startswith("lib/arm64-v8a/") and x.filename.endswith(".so")]
        if not natives:
            errors.append("ARM64 native libraries not found")
        report = []
        for item in natives:
            elf = elf_16k(archive.read(item))
            aligned = item.compress_type != zipfile.ZIP_STORED or zip_data_offset(raw,item) % PAGE == 0
            report.append({"name": item.filename, "elf16k": elf, "zip16k_or_compressed": aligned})
            if strict_page_size and not (elf and aligned):
                errors.append(f"16 KiB compatibility check failed: {item.filename}")
        result = {"file": str(apk), "bytes": Path(apk).stat().st_size, **info, "native": report, "errors": errors}
        return result


def main():
    p = argparse.ArgumentParser()
    p.add_argument("apk", type=Path)
    p.add_argument("--target", type=int, default=36)
    p.add_argument("--package", default="com.fermimirza.nusantaratd")
    p.add_argument("--strict-page-size", action="store_true")
    a = p.parse_args()
    try:
        result = verify(a.apk, a.target, a.package, a.strict_page_size)
        print(json.dumps(result, indent=2))
        return 1 if result["errors"] else 0
    except (OSError, ValueError, KeyError, IndexError, struct.error, zipfile.BadZipFile) as exc:
        print(f"APK validation failed: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
