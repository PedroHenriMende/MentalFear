using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Quarto13Scene
{
    private void MakeBlueDoor(Transform hinge)
    {
        var paint = Mat("MF Porta azul - esmalte", "#FFFFFF");
        paint.SetTexture("_BaseMap", BlueDoorPaint());
        paint.SetFloat("_Smoothness", .38f);

        var steel = Mat("MF Porta azul - aço", "#8C9696");
        steel.SetFloat("_Metallic", .65f);
        steel.SetFloat("_Smoothness", .34f);

        var leaf = Node("Porta azul MF", hinge, Vector3.zero);
        // As quatro chapas deixam um vão real para enxergar o interior.
        Box("Chapa inferior", leaf, new Vector3(.62f, .68f, 0), new Vector3(1.24f, 1.36f, .085f), paint);
        Box("Chapa superior", leaf, new Vector3(.62f, 2.005f, 0), new Vector3(1.24f, .31f, .085f), paint);
        Box("Chapa esquerda", leaf, new Vector3(.195f, 1.61f, 0), new Vector3(.39f, .50f, .085f), paint);
        Box("Chapa direita", leaf, new Vector3(1.045f, 1.61f, 0), new Vector3(.39f, .50f, .085f), paint);

        Box("Moldura superior", leaf, new Vector3(.62f, 1.86f, 0), new Vector3(.50f, .042f, .102f), steel);
        Box("Moldura inferior", leaf, new Vector3(.62f, 1.36f, 0), new Vector3(.50f, .042f, .102f), steel);
        Box("Moldura esquerda", leaf, new Vector3(.39f, 1.61f, 0), new Vector3(.042f, .50f, .102f), steel);
        Box("Moldura direita", leaf, new Vector3(.85f, 1.61f, 0), new Vector3(.042f, .50f, .102f), steel);

        var pane = Box("Vidro aramado", leaf, new Vector3(.62f, 1.61f, 0),
            new Vector3(.42f, .46f, .007f), BlueDoorGlass());
        pane.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        for (int i = -3; i <= 3; i++)
        {
            Box("Arame vertical", leaf, new Vector3(.62f + i * .052f, 1.61f, 0),
                new Vector3(.0026f, .46f, .003f), steel);
            Box("Arame horizontal", leaf, new Vector3(.62f, 1.61f + i * .056f, 0),
                new Vector3(.42f, .0026f, .003f), steel);
        }

        Box("Chapa de proteção", leaf, new Vector3(.62f, .19f, -.047f), new Vector3(1.17f, .27f, .015f), steel);
        Box("Espelho da maçaneta", leaf, new Vector3(1.12f, 1.01f, -.05f), new Vector3(.11f, .23f, .018f), steel);
        var spindle = Primitive(PrimitiveType.Cylinder, "Eixo da maçaneta", leaf,
            new Vector3(1.12f, 1.05f, -.085f), new Vector3(.048f, .036f, .048f), steel);
        spindle.localRotation = Quaternion.Euler(90, 0, 0);
        var handle = Primitive(PrimitiveType.Capsule, "Alavanca", leaf,
            new Vector3(1.057f, 1.05f, -.119f), new Vector3(.036f, .085f, .036f), steel);
        handle.localRotation = Quaternion.Euler(0, 0, 90);
        for (int i = 0; i < 3; i++)
            Primitive(PrimitiveType.Cylinder, "Pino de dobradiça", leaf,
                new Vector3(.014f, .31f + i * .74f, -.044f), new Vector3(.036f, .055f, .036f), steel);
    }

    private Material BlueDoorGlass()
    {
        var material = Mat("MF Porta azul - vidro", "#526C7090");
        material.SetFloat("_Surface", 1);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0);
        material.SetFloat("_Smoothness", .58f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetShaderPassEnabled("ShadowCaster", false);
        material.renderQueue = (int)RenderQueue.Transparent;
        return material;
    }

    private static Texture2D BlueDoorPaint()
    {
        string path = Generated + "/MF Porta azul - desgaste.asset";
        var saved = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (saved != null) return saved;

        const int size = 512;
        var texture = new Texture2D(size, size, TextureFormat.RGB24, true)
        {
            name = "MF Porta azul - desgaste",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear
        };
        var paint = Hex("#436B7C");
        var primer = Hex("#74746B");
        var oxide = Hex("#513D33");
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float variation = Mathf.PerlinNoise(x / 83f + 31f, y / 69f + 7f);
            float flake = Mathf.PerlinNoise(x / 11f + 13f, y / 9f + 53f);
            float streak = Mathf.PerlinNoise(x / 8f + 2f, y / 173f + 19f);
            int edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
            float wear = flake + .27f * Mathf.Exp(-edge / 13f);
            Color color = wear > .80f
                ? Color.Lerp(primer, oxide, Mathf.InverseLerp(.80f, 1.02f, wear))
                : paint * (.73f + variation * .38f + streak * .16f);
            pixels[y * size + x] = color;
        }
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }
}
