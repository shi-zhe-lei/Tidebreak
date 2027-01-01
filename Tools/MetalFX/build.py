"""Build or verify a local, ad-hoc signed universal TideMetal.dylib.

Windows uses the Unity WebGL clang frontend and the Darwin tools from Unity Burst.
macOS uses Xcode command-line tools. No binary is stored in the source tree by default.
"""
import argparse
import hashlib
import os
from pathlib import Path
import struct
import subprocess
import sys
import tempfile


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
ARCHES = {0x01000007: "x86_64", 0x0100000C: "arm64"}
EXPORTS = {
    "_UnityPluginLoad", "_UnityPluginUnload", "_TBMetalCapabilities", "_TBMetalGetEvent",
    "_TBMetalState", "_TBMetalPrepare", "_TBMetalDiscard", "_TBMetalFrameSize",
    "_TBMetalFault", "_TBMetalRetry", "_TBMetalDetails",
}
LIBRARIES = {
    "/usr/lib/libSystem.B.dylib": (
        "_dlopen", "_malloc", "_free", "_memcpy", "_memmove", "_memset", "___stack_chk_fail",
        "___stack_chk_guard", "__Unwind_Resume", "dyld_stub_binder", "_snprintf", "_write",
    ),
    "/usr/lib/libobjc.A.dylib": (
        "_objc_getClass", "_objc_msgSend", "_objc_autoreleasePoolPush", "_objc_autoreleasePoolPop",
        "_objc_begin_catch", "_objc_end_catch", "_OBJC_EHTYPE_id", "___objc_personality_v0",
        "_objc_release", "_objc_retain", "_objc_autorelease", "_objc_exception_rethrow",
    ),
    # The compiler emits an exception cleanup guard for @finally even with C++ exceptions off.
    "/usr/lib/libc++.1.dylib": ("__ZSt9terminatev", "___cxa_begin_catch"),
}
FLAGS = [
    "-x", "objective-c++", "-std=c++17", "-O2", "-fPIC", "-nostdinc", "-fvisibility=hidden",
    "-fno-rtti", "-fno-objc-arc", "-fexceptions", "-fobjc-exceptions", "-fno-cxx-exceptions",
]


def editor_data(editor):
    """Accept an Editor folder, a Unity executable, the Mac app or its Contents folder."""
    if editor is None:
        version = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text("utf-8-sig").splitlines()[0]
        version = version.split(":", 1)[1].strip()
        if sys.platform == "win32":
            editor = Path(os.environ["ProgramFiles"]) / "Unity/Hub/Editor" / version / "Editor"
        else:
            editor = Path("/Applications/Unity/Hub/Editor") / version / "Unity.app"
    editor = Path(editor).expanduser().resolve()
    if editor.is_file():
        editor = editor.parent
    for folder in (editor, editor / "Data", editor / "Contents", editor.parent, editor / "Editor/Data"):
        if (folder / "PluginAPI/IUnityGraphicsMetal.h").is_file():
            return folder
    raise FileNotFoundError("Missing Unity PluginAPI. Specify --unity with a matching Unity installation.")


def link_stub(work, install_name, symbols):
    """Declare the system libraries' imported names for ld64 without shipping an Apple SDK."""
    stub = work / Path(install_name).with_suffix(".tbd").name
    text = f"""--- !tapi-tbd-v3
archs: [ x86_64, arm64 ]
platform: macosx
install-name: '{install_name}'
current-version: 1
compatibility-version: 1
exports:
  - archs: [ x86_64, arm64 ]
    symbols: [ {', '.join(symbols)} ]
...
"""
    stub.write_bytes(text.encode("ascii"))
    return stub


def run(*args):
    subprocess.run([os.fspath(arg) for arg in args], check=True)


def windows(data, source, output):
    """Use frontend-only bitcode to reach Burst's arm64 backend from the WebGL clang installation."""
    clang = data / "PlaybackEngines/WebGLSupport/BuildTools/Emscripten/llvm/clang.exe"
    burst = data / "Tools/Burst/Client/bcl"
    linker = burst / "burst-lld-21-hostwin.exe"
    lipo = burst / "hostwin/llvm-lipo.exe"
    if not all(tool.is_file() for tool in (clang, linker, lipo)):
        raise FileNotFoundError("Windows builds need Unity 6000.6 with WebGL Support and Burst LLVM 21.")
    stubs = [link_stub(output.parent, name, names) for name, names in LIBRARIES.items()]
    slices = []
    for arch in ARCHES.values():
        folder = output.parent / arch
        folder.mkdir()
        binary = folder / output.name
        bitcode = folder / "TideMetal.bc"
        # Unity's clang 22 has no arm64 backend. Leave optimization to LLD 21's LTO pass and
        # suppress version-dependent lifetime intrinsics and frame attributes in the frontend.
        run(clang, *FLAGS, "-I", data / "PluginAPI", "-target", f"{arch}-apple-macos11",
            "-Xclang", "-disable-llvm-passes", "-Xclang", "-disable-lifetime-markers",
            "-mno-omit-leaf-frame-pointer", "-fno-omit-frame-pointer",
            "-emit-llvm", "-c", source, "-o", bitcode)
        run(linker, "-flavor", "darwin", "-arch", arch, "-platform_version", "macos", "11.0", "11.0",
            "-adhoc_codesign", "-dylib", "-install_name", "@rpath/" + output.name,
            bitcode, *stubs, "-o", binary)
        slices.append(binary)
    run(lipo, "-create", *slices, "-output", output)


def macos(data, source, output):
    """Use the native Darwin linker and sign the final fat library with an ad-hoc identity."""
    run("xcrun", "clang++", *FLAGS, "-I", data / "PluginAPI", "-arch", "x86_64", "-arch", "arm64",
        "-mmacosx-version-min=11.0", "-dynamiclib", "-nostdlib", "-Wl,-install_name,@rpath/" + output.name,
        source, "-lSystem", "-lobjc", "-lc++", "-o", output)
    run("/usr/bin/codesign", "--force", "--sign", "-", "--timestamp=none", output)
    run("/usr/bin/codesign", "--verify", "--strict", "--all-architectures", output)


def code_pages(binary, start, size):
    """Verify the ad-hoc signature's SHA-256 page hashes on Windows as well as on macOS."""
    magic, length, count = struct.unpack_from(">III", binary, start)
    if magic != 0xFADE0CC0 or length > size or start + size > len(binary):
        raise ValueError("Missing embedded Mach-O signature")
    entries = dict(struct.iter_unpack(">II", binary[start + 12:start + 12 + count * 8]))
    if 0 not in entries:
        raise ValueError("Missing primary code directory")
    offset = start + entries[0]
    header, length, _, flags, table, _, _, pages, limit = struct.unpack_from(">9I", binary, offset)
    width, kind, _, shift = struct.unpack_from("4B", binary, offset + 36)
    if header != 0xFADE0C02 or not (flags & 2) or kind != 2 or width != 32 or not 12 <= shift <= 16:
        raise ValueError("Expected an ad-hoc SHA-256 code directory")
    page_size = 1 << shift
    if limit != start or pages != (limit + page_size - 1) // page_size or table + pages * width > length:
        raise ValueError("Invalid signature coverage")
    for index in range(pages):
        page = binary[index * page_size:min(limit, (index + 1) * page_size)]
        digest = offset + table + index * width
        if hashlib.sha256(page).digest() != binary[digest:digest + width]:
            raise ValueError(f"Bad Mach-O signature at code page {index}")
    return pages


def verify_slice(binary, cpu):
    magic, kind, _, filetype, commands = struct.unpack_from("<5I", binary)
    if (magic, kind, filetype) != (0xFEEDFACF, cpu, 6):
        raise ValueError("Expected a 64-bit Mach-O dynamic library")
    offset = 32
    exports, imports = set(), set()
    signature = None
    for _ in range(commands):
        cmd, size = struct.unpack_from("<II", binary, offset)
        if size < 8 or offset + size > len(binary):
            raise ValueError("Invalid Mach-O load command")
        if cmd == 0x02:  # LC_SYMTAB
            symbols, count, strings, _ = struct.unpack_from("<4I", binary, offset + 8)
            for i in range(count):
                index, symbol_type = struct.unpack_from("<IB", binary, symbols + i * 16)
                if symbol_type == 0x0F:  # N_SECT | N_EXT
                    exports.add(binary[strings + index:].split(b"\0", 1)[0].decode())
        if cmd == 0x0C:  # LC_LOAD_DYLIB
            name, = struct.unpack_from("<I", binary, offset + 8)
            imports.add(binary[offset + name:offset + size].split(b"\0", 1)[0].decode())
        if cmd == 0x1D:  # LC_CODE_SIGNATURE
            signature = struct.unpack_from("<II", binary, offset + 8)
        offset += size
    if not EXPORTS <= exports:
        raise ValueError(f"Missing native exports {sorted(EXPORTS - exports)}")
    if not {"/usr/lib/libSystem.B.dylib", "/usr/lib/libobjc.A.dylib"} <= imports:
        raise ValueError("Missing the Objective-C runtime or libSystem dependency")
    if not signature:
        raise ValueError("Unsigned architecture")
    print(ARCHES[cpu], len(EXPORTS), "required exports,", code_pages(binary, *signature), "signed pages")


def verify(path):
    """Check architecture, signed pages and the C ABI without running the plug-in."""
    data = path.read_bytes()
    magic, count = struct.unpack_from(">II", data)
    if magic not in (0xCAFEBABE, 0xCAFEBABF) or count != 2:
        raise ValueError("Expected a two-slice universal dylib")
    layout = ">IIIII" if magic == 0xCAFEBABE else ">IIQQII"
    found = set()
    for i in range(count):
        cpu, _, offset, size, align, *_ = struct.unpack_from(layout, data, 8 + i * struct.calcsize(layout))
        if cpu not in ARCHES or cpu in found or offset + size > len(data) or offset % (1 << align):
            raise ValueError("Invalid architecture table")
        found.add(cpu)
        verify_slice(data[offset:offset + size], cpu)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    action = parser.add_mutually_exclusive_group(required=True)
    action.add_argument("-o", "--output", type=Path, help="Destination for TideMetal.dylib")
    action.add_argument("--verify", type=Path, help="Verify an existing universal library without building")
    parser.add_argument("--unity", type=Path, default=os.environ.get("UNITY_EDITOR_PATH"),
                        help="Unity Editor folder, Unity executable or Mac app")
    args = parser.parse_args()
    if args.verify:
        verify(args.verify)
        return
    if sys.platform not in ("win32", "darwin"):
        parser.error("Build on Windows or macOS")
    output = args.output.expanduser().absolute()
    if output.suffix != ".dylib":
        parser.error("Use a .dylib output path")
    data = editor_data(args.unity)
    source = HERE / "TideMetal.mm"
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="tide-metal-", dir=output.parent) as temp:
        candidate = Path(temp) / output.name
        (windows if sys.platform == "win32" else macos)(data, source, candidate)
        verify(candidate)
        candidate.replace(output)
    print(output)


if __name__ == "__main__":
    main()
