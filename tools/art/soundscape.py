"""Extract original CC0 files byte for byte. Pass the archive directory and optional --check."""
import hashlib
from pathlib import Path
import sys
import zipfile

out = Path(__file__).resolve().parents[2] / "code/Assets/RealmOfInk/Combat/Resources/Echo"
out.mkdir(exist_ok=True)
source = Path(sys.argv[1])

def checked(filename, digest):
    data=(source/filename).read_bytes()
    if hashlib.sha256(data).hexdigest()!=digest:
        raise ValueError(filename)
    return data

rain=checked("Dark_Rainy_Night(ambience).ogg","115c233f9f8bc793f12723030aaae6cfda923e565c32a8e54bb274b2a8199ee1")
checked("sci-fi-sounds.zip","119340f351a5098ad814f78719438c0da355a9ce8a4c8a3af6a8d48aa3d49e04")
library=zipfile.ZipFile(source/"sci-fi-sounds.zip")

def bank(name,digest):
    checked(name,digest)
    return zipfile.ZipFile(source/name)

steps=bank("5701.zip","987d072b7deaa65177e005ddd8185f2351be7c9a76cd7575dea560549c39b33b")
swish=bank("swishes-sound-pack.zip","7980215241b739a787dcf26f660ce510bb237900968789395a86911619795693")
rpg=bank("rpg-sound-pack.zip","f80754a9c04854e30c9da89d0186540ad097309d98b41387b6e83029e2601421")

def extract(name, data):
    target = out / name
    if "--check" not in sys.argv:
        target.write_bytes(data)
    if target.read_bytes() != data:
        raise ValueError(name)
    print(name, hashlib.sha256(data).hexdigest())

extract("Rain.ogg", rain)
extract("Stone.ogg", steps.read("stone01.ogg"))
for i in range(3):
    extract(f"Wood{i}.ogg", steps.read(f"wood0{i+1}.ogg"))
    extract(f"Crack{i}.ogg", library.read(f"Audio/explosionCrunch_00{i}.ogg"))
extract("Rupture.ogg", library.read("Audio/lowFrequency_explosion_000.ogg"))
extract("Burst.ogg", library.read("Audio/explosionCrunch_003.ogg"))
extract("Veil.ogg", library.read("Audio/forceField_002.ogg"))
extract("Brush.wav", swish.read("swishes/swish-2.wav"))
extract("Ink.wav", swish.read("swishes/swish-11.wav"))
extract("Gate.wav", rpg.read("RPG Sound Pack/battle/spell.wav"))
extract("Call.wav", rpg.read("RPG Sound Pack/NPC/gutteral beast/mnstr5.wav"))
