using UnityEngine;

public sealed partial class Quarto13Scene
{
    private static void ApplyNormal(Material material, string normalPath)
    {
        var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(normalPath);
        if (importer.textureType != UnityEditor.TextureImporterType.NormalMap)
        {
            importer.textureType = UnityEditor.TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        material.SetTexture("_BumpMap", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.EnableKeyword("_NORMALMAP");
        UnityEditor.EditorUtility.SetDirty(material);
    }
}
