"""Packs the game's Content folder into one zip for the browser build (main.js downloads it).   pack_content.py <output.zip>"""
import sys, zipfile
from pathlib import Path
SRC = Path(__file__).resolve().parents[2] / "src" / "SantaShift.Game" / "Content"
UNUSED = {"models/prop_door.glb", "models/village_stable.glb"}  # as in SantaShift.Game.csproj

def pack(out):
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for f in sorted(SRC.rglob("*")):
            name = f.relative_to(SRC).as_posix()
            if f.is_file() and f.name != ".gitkeep" and name not in UNUSED: z.write(f, name)
    return Path(out).stat().st_size

if __name__ == "__main__": print(f"{pack(sys.argv[1]) / 1e6:.1f} MB")
