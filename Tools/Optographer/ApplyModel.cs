using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

using UnityEditor;
using UnityEditor.SceneManagement;

using EyeMaze;

const string CACHE = "Builds/OptoSwap/Prepared/";
const string DEST = "Assets/Arts/Investigation/Opto/";
string cacheKey = File.ReadAllText(CACHE + "source.txt").Trim();
if (cacheKey.Length != 40 || !cacheKey.All(Uri.IsHexDigit)) throw new InvalidDataException("Missing model cache.");
string source = CACHE + cacheKey + "/";
var scene = SceneManager.GetActiveScene();
if (scene.path != "Assets/Scenes/CoreLoop/Investigation.unity" || scene.isDirty || Application.isPlaying || EditorApplication.isCompiling)
    throw new InvalidOperationException("Open a saved Investigation scene in edit mode.");

var nodes = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true)).ToArray();
var station = nodes.Select(t => t.GetComponent<OptographerStation>()).Single(c => c);
var serialized = new SerializedObject(station);
var fans = serialized.FindProperty("_fans");
var board = nodes.Single(t => t.name == "Readout");
var card = AssetDatabase.LoadAssetAtPath<Material>(DEST + "MI_ComputerCards_A01.mat");
if (fans == null || !card || board.GetComponent<MeshRenderer>().sharedMaterial != card)
    throw new InvalidOperationException("Check the fan script and the board material.");

// 원본 FBX의 기준 좌표로 메시만 변환한다. 작업자가 조절한 씬 배치는 유지한다.
var origin = new Vector3(-5.35f, .30643f, -.948884f);
float scale = (.30643f + 3.2018366f) / (.30643f + 2.9881573f);
var basePivot = new Vector3(-1.2744f, -.3876f, -.13333333f);
var basis = Quaternion.Euler(0f, 180f, 0f);
var parts = new Dictionary<string, Vector3>
{
    ["Chassis"] = basePivot, ["Optics"] = basePivot, ["Board"] = basePivot,
    ["Dial"] = new Vector3(-5.35f, -2.711006f, -.7666667f)
};
if (File.Exists(source + "Key.bin")) parts["Key"] = new Vector3(-6.666335f, -2.611727f, -.737101f);
foreach (string wing in new[] { "Wing_1", "Wing_2" })
{
    using var reader = new BinaryReader(File.OpenRead(source + wing + ".pivot"));
    var hub = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
    parts[wing] = origin + (hub - origin) * scale;
    var child = board.Find(wing);
    if (child && (!child.GetComponent<MeshFilter>() || !child.GetComponent<MeshRenderer>()))
        throw new InvalidOperationException("Unexpected child " + wing);
}

var report = new List<string>();
var meshes = new Dictionary<string, Mesh>();
foreach (var part in parts)
{
    var vertices = new List<Vector3>();
    var normals = new List<Vector3>();
    var uv = new List<Vector2>();
    var sections = new List<int[]>();
    string[] groups = part.Key == "Optics" ? new[] { "Optics", "Marks" } : new[] { part.Key };
    foreach (string group in groups)
    {
        using var reader = new BinaryReader(File.OpenRead(source + group + ".bin"));
        int offset = vertices.Count;
        int count = reader.ReadInt32();
        int length = reader.ReadInt32();
        if (count <= 0 || length % 3 != 0 || reader.BaseStream.Length != 8L + 32L * count + 4L * length)
            throw new InvalidDataException(group);
        var inverse = part.Key.StartsWith("Wing_") ? Quaternion.identity : Quaternion.Inverse(basis);
        for (int i = 0; i < count; i++)
        {
            var position = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            vertices.Add(inverse * (origin + (position - origin) * scale - part.Value));
            normals.Add(inverse * new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()));
            uv.Add(new Vector2(reader.ReadSingle(), reader.ReadSingle()));
        }
        var indices = new int[length];
        for (int i = 0; i < length; i++) indices[i] = reader.ReadInt32() + offset;
        sections.Add(indices);
    }
    var model = new Mesh { name = "Opto_" + part.Key, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
    model.SetVertices(vertices);
    model.SetNormals(normals);
    model.SetUVs(0, uv);
    model.subMeshCount = sections.Count;
    for (int i = 0; i < sections.Count; i++) model.SetTriangles(sections[i], i);
    model.RecalculateBounds();
    model.RecalculateTangents();
    var old = AssetDatabase.LoadAssetAtPath<Mesh>(DEST + model.name + ".asset");
    if (old && (EditorUtility.IsDirty(old) || (old.bounds.center - model.bounds.center).magnitude > .05f || (old.bounds.size - model.bounds.size).magnitude > .12f))
        throw new InvalidOperationException("Check pivot or extents of " + model.name);
    meshes[part.Key] = model;
}

foreach (string key in parts.Keys)
{
    var model = meshes[key];
    string path = DEST + model.name + ".asset";
    var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
    if (!asset)
    {
        AssetDatabase.CreateAsset(model, path);
        asset = model;
    }
    else
    {
        EditorUtility.CopySerialized(model, asset);
        UnityEngine.Object.DestroyImmediate(model);
        EditorUtility.SetDirty(asset);
    }
    AssetDatabase.SaveAssetIfDirty(asset);
    report.Add(key + " " + asset.vertexCount + " / " + asset.triangles.Length / 3);
    if (!key.StartsWith("Wing_")) continue;
    var rotor = board.Find(key);
    if (!rotor)
    {
        var obj = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer));
        obj.layer = board.gameObject.layer;
        rotor = obj.transform;
        rotor.SetParent(board, false);
        rotor.localPosition = Quaternion.Inverse(basis) * (parts[key] - basePivot);
        rotor.localRotation = Quaternion.Inverse(basis);
        Undo.RegisterCreatedObjectUndo(obj, "옵토그래퍼 팬 추가");
    }
    var filter = rotor.GetComponent<MeshFilter>();
    var renderer = rotor.GetComponent<MeshRenderer>();
    if (filter.sharedMesh != asset) filter.sharedMesh = asset;
    if (renderer.sharedMaterial != card) renderer.sharedMaterial = card;
    var field = fans.FindPropertyRelative(key == "Wing_1" ? "_wing1" : "_wing2");
    if (field.objectReferenceValue != rotor) field.objectReferenceValue = rotor;
}
serialized.ApplyModifiedProperties();
if (scene.isDirty && !EditorSceneManager.SaveScene(scene)) throw new IOException("Scene save failed.");
SceneView.RepaintAll();
return report;
