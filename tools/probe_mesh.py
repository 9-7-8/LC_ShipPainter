"""Exports the meshes of named ship parts as OBJ and prints each submesh's size and UV range. Read-only on the game.
Usage: python -I probe_mesh.py "<game>/Lethal Company_Data" level3 outdir ShipInside ShipHull ..."""
import os, sys
import UnityPy

data, level, outdir, names = sys.argv[1], sys.argv[2], sys.argv[3], set(sys.argv[4:])
os.makedirs(outdir, exist_ok=True)
env = UnityPy.load(os.path.join(data, level))
for o in env.objects:
    if o.type.name != "MeshFilter": continue
    mf = o.read()
    go = mf.m_GameObject.read()
    if go.m_Name not in names or not mf.m_Mesh.path_id: continue
    m = mf.m_Mesh.read()
    obj = m.export()
    open(os.path.join(outdir, go.m_Name + ".obj"), "w").write(obj)
    # per submesh: vertices used, their bounds and UV ranges
    vs, uvs, faces, sub = [], [], [], -1
    subs = {}
    for line in obj.splitlines():
        p = line.split()
        if not p: continue
        if p[0] == "v": vs.append(tuple(map(float, p[1:4])))
        elif p[0] == "vt": uvs.append(tuple(map(float, p[1:3])))
        elif p[0] in ("g", "usemtl", "o"): sub += 1 if p[0] == "g" else 0
        elif p[0] == "f":
            for t in p[1:]:
                a = t.split("/")
                subs.setdefault(max(sub, 0), set()).add((int(a[0]) - 1, int(a[1]) - 1 if len(a) > 1 and a[1] else int(a[0]) - 1))
    print(f"== {go.m_Name}: mesh {m.m_Name}, {len(vs)} verts, {len(m.m_SubMeshes)} submeshes")
    for s, idx in sorted(subs.items()):
        xs = [vs[i][0] for i, _ in idx]; ys = [vs[i][1] for i, _ in idx]; zs = [vs[i][2] for i, _ in idx]
        us = [uvs[j][0] for _, j in idx if j < len(uvs)]; ws = [uvs[j][1] for _, j in idx if j < len(uvs)]
        print(f"  sub {s}: {len(idx)} corners  x {min(xs):.2f}..{max(xs):.2f}  y {min(ys):.2f}..{max(ys):.2f}  z {min(zs):.2f}..{max(zs):.2f}"
              + (f"  u {min(us):.2f}..{max(us):.2f}  v {min(ws):.2f}..{max(ws):.2f}" if us else "  no uv"))
