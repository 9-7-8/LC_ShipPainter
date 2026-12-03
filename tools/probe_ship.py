"""Lists the ship's parts (everything under Environment/HangarShip) from the game's own files, with each part's materials, their
textures and the mesh's size and UV range. Read-only. Usage: python -I probe_ship.py "<game>/Lethal Company_Data" out.txt"""
import os, sys
import UnityPy

data, out = sys.argv[1], sys.argv[2]
lines = []


def scene_with(name):
    for f in sorted(os.listdir(data)):
        if not f.startswith("level") or "." in f: continue
        env = UnityPy.load(os.path.join(data, f))
        for o in env.objects:
            if o.type.name == "GameObject":
                try:
                    if o.read().m_Name == name: return f, env
                except Exception: pass
    return None, None


level, env = scene_with("HangarShip")
lines.append(f"scene file: {level}")
gos = {}
for o in env.objects:
    if o.type.name == "GameObject": gos[o.path_id] = o


def name_of(go):
    return go.m_Name


def path_of(tr):
    parts = []
    while tr is not None:
        go = tr.m_GameObject.read()
        parts.append(go.m_Name)
        tr = tr.m_Father.read() if tr.m_Father.path_id else None
    return "/".join(reversed(parts))


def tex_info(mat):
    t = []
    for k, v in mat.m_SavedProperties.m_TexEnvs:
        if v.m_Texture.path_id:
            try:
                tx = v.m_Texture.read()
                t.append(f"{k}={tx.m_Name}({tx.m_Width}x{tx.m_Height}) scale={v.m_Scale.x:.2f},{v.m_Scale.y:.2f}")
            except Exception as e: t.append(f"{k}=?")
    cols = []
    for k, c in mat.m_SavedProperties.m_Colors:
        if k in ("_BaseColor", "_Color", "_EmissiveColor"): cols.append(f"{k}=({c.r:.2f},{c.g:.2f},{c.b:.2f},{c.a:.2f})")
    shader = "?"
    try: shader = mat.m_Shader.read().m_ParsedForm.m_Name if mat.m_Shader.path_id else "none"
    except Exception:
        try: shader = mat.m_Shader.read().m_Name
        except Exception: pass
    return f"[{shader}] " + " ".join(cols) + " " + " ".join(t)


mats_seen = {}
for o in env.objects:
    if o.type.name != "MeshRenderer": continue
    r = o.read()
    go = r.m_GameObject.read()
    tr = None
    for c in go.m_Component:
        cc = c.component if hasattr(c, "component") else c
        try:
            x = cc.read()
            if x.object_reader.type.name == "Transform": tr = x
        except Exception: pass
    if tr is None: continue
    p = path_of(tr)
    if "HangarShip" not in p: continue
    mesh_txt = ""
    for c in go.m_Component:
        cc = c.component if hasattr(c, "component") else c
        try:
            x = cc.read()
            if x.object_reader.type.name == "MeshFilter" and x.m_Mesh.path_id:
                m = x.m_Mesh.read()
                b = m.m_LocalAABB
                mesh_txt = f"mesh={m.m_Name} size=({b.m_Extent.x*2:.1f},{b.m_Extent.y*2:.1f},{b.m_Extent.z*2:.1f}) subs={len(m.m_SubMeshes)} verts={m.m_VertexCount}"
        except Exception: pass
    lines.append(f"{p}  layer={go.m_Layer}  {mesh_txt}")
    for i, mp in enumerate(r.m_Materials):
        if not mp.path_id: continue
        try:
            mat = mp.read()
            lines.append(f"    [{i}] {mat.m_Name}  {tex_info(mat)}")
        except Exception as e:
            lines.append(f"    [{i}] ? {e}")
open(out, "w", encoding="utf-8").write("\n".join(lines))
print(len(lines), "lines")
