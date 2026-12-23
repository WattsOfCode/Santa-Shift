"""Makes the browser version: publish/SantaShift-Web.zip, ready for itch.io ("This file will be played in the browser").

    py tools/web/make_web.py [folder of a .NET 10 SDK that has the wasm-tools workload]

Without a folder it uses the dotnet on the PATH (once: dotnet workload install wasm-tools). The first build takes a good while (it compiles
one piece at a time, to be gentle on memory), later ones less. To try the result, serve the unpacked zip over http (py -m http.server): browsers won't run it straight from a folder.
"""
import os, shutil, subprocess, sys, zipfile
from pathlib import Path
from pack_content import pack

ROOT = Path(__file__).resolve().parents[2]
OUT, ZIP = ROOT / "publish" / "_web", ROOT / "publish" / "SantaShift-Web.zip"

def main():
    sdk = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else None
    tmp = OUT.parent / "_tmp"; shutil.rmtree(OUT, ignore_errors=True); tmp.mkdir(parents=True, exist_ok=True)
    env = {**os.environ, "MONO_GC_PARAMS": "nursery-size=64m", "TMP": str(tmp), "TEMP": str(tmp)}
    if sdk: env |= {"DOTNET_ROOT": str(sdk), "PATH": f"{sdk}{os.pathsep}{env['PATH']}"}
    dotnet = str(sdk / "dotnet") if sdk else "dotnet"
    subprocess.run([dotnet, "publish", str(ROOT / "src" / "SantaShift.Web"), "-c", "Release", "-p:RunAOTCompilation=true", "-p:DisableParallelAot=true", "-p:DisableParallelEmccCompile=true", "-o", str(OUT), "--nologo", "-v", "quiet"], check=True, env=env)
    site = OUT / "wwwroot"; pack(site / "content.zip")
    for name in ("LICENSE.txt", "THIRD_PARTY_NOTICES.md", "ASSET_CREDITS.md"): shutil.copy(ROOT / name, site)
    ZIP.unlink(missing_ok=True)
    with zipfile.ZipFile(ZIP, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for f in sorted(site.rglob("*")):
            if f.is_file() and f.suffix not in (".br", ".gz", ".map", ".pdb", ".symbols"): z.write(f, f.relative_to(site).as_posix())  # itch.io compresses for itself
        n, big = len(z.infolist()), sum(i.file_size for i in z.infolist())
    shutil.rmtree(OUT); shutil.rmtree(tmp, ignore_errors=True)
    print(f"Made {ZIP}: {ZIP.stat().st_size / 1e6:.1f} MB, {n} files, {big / 1e6:.0f} MB unpacked")

if __name__ == "__main__": main()
