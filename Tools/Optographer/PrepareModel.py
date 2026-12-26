"""Build the investigation-room meshes from the folder FBX. Run in a fresh Blender background process."""
import struct
import sys
from pathlib import Path

import bpy
import numpy as np


source, destination = map(Path, sys.argv[sys.argv.index("--") + 1:])
if not bpy.app.background or source.name.lower() != "opto.fbx" or not source.is_file():
    raise ValueError("Run Blender in background mode with the original Opto.fbx")
destination.mkdir(parents=True, exist_ok=True)
root = destination.as_posix() + "/"


def extract():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=str(source))
    names = {"Observation Lens": "OptoBody", "Object020": "OptoCard", "Wing_1": "Wing_1", "Wing_2": "Wing_2"}
    if set(names) != {obj.name for obj in bpy.context.scene.objects if obj.type == "MESH"}:
        raise ValueError("FBX objects changed. Check the board and both separate wings.")
    for name, filename in names.items():
        obj = bpy.data.objects[name]
        bpy.ops.object.select_all(action="DESELECT")
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        if name != "Observation Lens":
            seams = obj.modifiers.new("BoardSurface", "DECIMATE")
            seams.decimate_type = "DISSOLVE"
            seams.angle_limit = 0.035
            seams.delimit = {"NORMAL", "UV", "SHARP"}
            bpy.ops.object.modifier_apply(modifier=seams.name)
            triangles = len(obj.data.loop_triangles)
            if triangles > 350000:
                detail = obj.modifiers.new("BoardDetail", "DECIMATE")
                detail.ratio = max(0.04, 300000 / triangles)
                detail.use_collapse_triangulate = True
                bpy.ops.object.modifier_apply(modifier=detail.name)
        bpy.ops.export_scene.fbx(
            filepath=root + filename + ".fbx", use_selection=True, object_types={"MESH"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", bake_anim=False,
            add_leaf_bones=False, mesh_smooth_type="OFF", path_mode="STRIP", use_triangles=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)


def attr(src, field, n, d=np.float32):
    ar = np.empty((len(src), n), dtype=d)
    src.foreach_get(field, ar.ravel())
    return ar


extract()
for prefix in ['Wing_1', 'Wing_2', 'OptoBody', 'OptoCard']:
    bpy.ops.wm.fbx_import(filepath=root+prefix+'.fbx')
    ob = bpy.context.selected_objects[0]
    mesh = ob.data
    print('model', ob.name, len(mesh.vertices), len(mesh.polygons), list(mesh.uv_layers.keys()), flush=True)
    mat = np.array(ob.matrix_world)
    pos = attr(mesh.vertices, 'co', 3)@mat[:3, :3].T+mat[:3, 3]
    print('bounds', pos.min(0), pos.max(0))
    loops = attr(mesh.loops, 'vertex_index', 1, np.int32).ravel()
    norms = attr(mesh.corner_normals, 'vector', 3)@np.linalg.inv(mat[:3, :3])
    norms/=np.maximum(0.000001, np.linalg.norm(norms, axis=1, keepdims=True))
    uv = attr(mesh.uv_layers[0].data, 'uv', 2)
    print('uv range', uv.min(0), uv.max(0))
    tris = attr(mesh.loop_triangles, 'loops', 3, np.int32)
    if prefix.startswith("Wing"):
        # Fit a hub ring in the front plane. The two FBX origins coincide away from the rotors.
        p = pos[:, [0, 2]]
        p = p[np.linalg.norm(p-(p.max(0)+p.min(0))*.5, axis=1)<.099]
        ids = np.random.default_rng(13).integers(0, len(p), (2500, 3))
        a, b, c = p[ids].transpose(1, 0, 2)
        m, n = b-a, c-a
        l = np.sum(m*m, axis=1)*.5
        h = np.sum(n*n, axis=1)*.5
        det = m[:, 0]*n[:, 1]-m[:, 1]*n[:, 0]
        det[np.abs(det)<1.e-10] = 1
        center = a+np.stack([l*n[:, 1]-h*m[:, 1], h*m[:, 0]-l*n[:, 0]], axis=1)/det[:, None]
        radii = np.linalg.norm(center-a, axis=1)
        score = (np.abs(np.linalg.norm(center[:, None, :]-p[None, :, :], axis=2)-radii[:, None])<.00001).sum(1)
        k = np.argmax(score)
        pts = p[np.abs(np.linalg.norm(p-center[k], axis=1)-radii[k])<.00001]
        if len(pts) < 30:
            raise ValueError("Cannot identify hub of " + prefix)
        x, z, _ = np.linalg.lstsq(np.column_stack([2*pts, np.ones(len(pts))]), (pts*pts).sum(axis=1), rcond=None)[0]
        pivot = [x, z, (pos[:, 1].min()+pos[:, 1].max())/2]
        print('CENTER', prefix, *pivot, 'support', len(pts), 'radius', radii[k], flush=True)
        np.asarray(pivot, dtype='<f4').tofile(root+prefix+'.pivot')
    if prefix=='OptoBody':
        # Group disconnected components before splitting the UV seams.
        par = np.arange(len(pos))
        def rootof(i):
            while par[i]!=i:
                par[i] = par[par[i]]
                i = par[i]
            return i
        for i, j in attr(mesh.edges, 'vertices', 2, np.int32):
            par[rootof(i)] = rootof(j)
        cc = np.array([rootof(i) for i in range(len(par))])
        grp = np.zeros(len(pos), dtype=np.int32)
        for i in np.unique(cc):
            mask = cc==i
            pts = pos[mask]
            mn, mx = pts.min(0), pts.max(0)
            x, y, z = (mn+mx)/2
            rr = np.hypot(pts[:, 0]+5.35, pts[:, 2]-.30643)
            if len(pts)==8 and rr.min()>2.0 and rr.max()<2.3 and -1.0<y<-.7: grp[mask] = 4
            elif abs(x+5.35)<.06 and abs(z-.306)<.06 and mx[1]<-.25: grp[mask] = 1
            elif abs(x+5.35)<.06 and -2.61<z<-2.26 and y<-.51: grp[mask] = 2
            elif -7.1<x<-6.15 and -2.70<z<-2.18 and y<-.64: grp[mask] = 3
        groups = grp[loops[tris[:, 0]]]
        names = ['Chassis', 'Optics', 'Dial', 'Key', 'Marks']
    else:
        groups = np.zeros(len(tris), dtype=np.int32)
        names = [prefix if prefix.startswith('Wing') else 'Board']
    for i, name in enumerate(names):
        # Unity uses XYZ = Blender XZY, which reverses the winding.
        tc = tris[groups==i][:, [0, 2, 1]].ravel()
        if not len(tc) and name == "Key":
            continue
        if not len(tc) or (name == "Marks" and len(tc) != 1440 * 3):
            raise ValueError("Check geometry of " + name)
        arr = np.column_stack((loops[tc], np.round(norms[tc], 6), uv[tc])).astype('<f4')
        _, loc, idx = np.unique(arr.view('V24').ravel(), return_index=True, return_inverse=True)
        where = tc[loc]
        coords = pos[loops[where]][:, [0, 2, 1]]
        data = np.column_stack((coords, norms[where][:, [0, 2, 1]], uv[where])).astype('<f4')
        print(name, len(loc), len(idx)//3, coords.min(0), coords.max(0), flush=True)
        with open(root+name+'.bin', 'wb') as f:
            f.write(struct.pack('<ii', len(data), len(idx)))
            data.tofile(f)
            idx.astype('<i4').tofile(f)
    bpy.ops.wm.read_factory_settings(use_empty=True)

