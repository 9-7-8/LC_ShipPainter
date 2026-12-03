"""Do the ship's wall materials accept HDRP decals, and which decal materials does the game have? Read-only.
Usage: python -I probe_decals.py "<game>/Lethal Company_Data" level3"""
import os, sys
import UnityPy

data, level = sys.argv[1], sys.argv[2]
want = {"HangarShipRoomMetal", "HangarShipHull", "HangarShipFloor", "HangarShipDoor1", "CatwalkGrate"}
env = UnityPy.load(os.path.join(data, level))
for o in env.objects:
    if o.type.name != "Material": continue
    m = o.read()
    floats = dict(m.m_SavedProperties.m_Floats)
    kw = getattr(m, "m_ValidKeywords", None) or getattr(m, "m_ShaderKeywords", "")
    if m.m_Name in want:
        print(m.m_Name, "SupportDecals=", floats.get("_SupportDecals"), "keywords=", kw)
# decal materials anywhere in the game
seen = set()
for f in sorted(os.listdir(data)):
    if "." in f and not f.endswith(".assets"): continue
    try: e = UnityPy.load(os.path.join(data, f))
    except Exception: continue
    for o in e.objects:
        if o.type.name != "Material": continue
        try: m = o.read()
        except Exception: continue
        try: sh = m.m_Shader.read().m_ParsedForm.m_Name
        except Exception: sh = ""
        if "Decal" in sh and m.m_Name not in seen:
            seen.add(m.m_Name); print("decal material:", f, m.m_Name, sh)
