using System;
using System.Collections.Generic;

using UnityEngine;

using UnityEditor;

const string ROOT = "Assets/Arts/Investigation/Opto/";
if (Application.isPlaying || EditorApplication.isCompiling)
    throw new InvalidOperationException("Exit play mode and wait for compilation.");

AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
var lit = AssetDatabase.LoadAssetAtPath<Shader>(ROOT + "OptographerSurface.shader");
if (!lit || ShaderUtil.ShaderHasError(lit)) throw new InvalidOperationException("Check the Optographer URP shader.");
var sets = new Dictionary<string, string[]>
{
    ["M_OptoBody"] = new[] { "AlbedoTransparency", "Normal", "MetallicSmoothness", "Emission" },
    ["MI_ComputerCards_A01"] = new[] { "AlbedoTransparency", "Normal", "MetallicSmoothness" }
};
var report = new List<string>();
var maps = new Dictionary<string, Texture2D>();
foreach (var set in sets)
{
    var target = AssetDatabase.LoadAssetAtPath<Material>(ROOT + set.Key + ".mat");
    if (!target || EditorUtility.IsDirty(target)) throw new InvalidOperationException("Check material " + set.Key);
    foreach (string slot in set.Value)
    {
        string key = set.Key + "_" + slot;
        string path = ROOT + "Texture/Opto_" + key + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) throw new InvalidOperationException("Missing " + path);
        var type = slot == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
        bool srgb = slot == "AlbedoTransparency" || slot == "Emission";
        bool changed = importer.textureType != type || importer.sRGBTexture != srgb ||
            importer.flipGreenChannel || importer.convertToNormalmap || importer.alphaIsTransparency ||
            importer.alphaSource != TextureImporterAlphaSource.FromInput || !importer.mipmapEnabled ||
            importer.maxTextureSize != 1024 || importer.textureCompression != TextureImporterCompression.CompressedHQ ||
            importer.anisoLevel != 4;
        if (changed)
        {
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.convertToNormalmap = false;
            importer.flipGreenChannel = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }
        maps[key] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (!maps[key]) throw new InvalidOperationException("Import failed " + path);
        report.Add(key + " " + maps[key].width + " " + maps[key].format);
    }
}

foreach (var set in sets)
{
    var target = AssetDatabase.LoadAssetAtPath<Material>(ROOT + set.Key + ".mat");
    var material = target.shader == lit ? new Material(target) : new Material(lit) { doubleSidedGI = true };
    material.name = target.name;
    material.SetTexture("_BaseMap", maps[set.Key + "_AlbedoTransparency"]);
    material.SetTexture("_BumpMap", maps[set.Key + "_Normal"]);
    material.SetTexture("_MetallicGlossMap", maps[set.Key + "_MetallicSmoothness"]);
    if (maps.TryGetValue(set.Key + "_Emission", out var emission))
    {
        material.SetTexture("_EmissionMap", emission);
        if (target.shader != lit) material.SetColor("_EmissionColor", new Color(1.5f, 1.5f, 1.5f));
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
    }
    EditorUtility.CopySerialized(material, target);
    UnityEngine.Object.DestroyImmediate(material);
    EditorUtility.SetDirty(target);
    AssetDatabase.SaveAssetIfDirty(target);
    report.Add(target.name + " " + target.shader.name);
}
SceneView.RepaintAll();
return report;