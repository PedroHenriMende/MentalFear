using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Quarto13Scene
{
    private enum Surface { Terrazzo, Azulejo, Reboco, Metal }
    private readonly Dictionary<string, Material> finishes = new Dictionary<string, Material>();
    private Material steel, copper, burgundy, cream, stripe;

    // As texturas são originais e repetíveis, com uma escala consistente entre salas.
    private Material Finish(Surface surface, float width, float height)
    {
        float metersPerRepeat = surface == Surface.Terrazzo ? 2.40f : 1.80f;
        var scale = new Vector2(width, height) / metersPerRepeat;
        Texture2D licensedFinish = surface switch
        {
            Surface.Reboco => storeProps?.WallFinish,
            Surface.Azulejo or Surface.Terrazzo => storeProps?.TileFinish,
            _ => null,
        };
        string key = $"{surface}_{scale.x.ToString("F2", CultureInfo.InvariantCulture)}x{scale.y.ToString("F2", CultureInfo.InvariantCulture)}";
        if (finishes.TryGetValue(key, out var existing)) return existing;
        var material = licensedFinish == null ? Mat(key, "#FFFFFF") : StoreFinish(key);
        material.SetTexture("_BaseMap", licensedFinish ?? SurfaceTexture(surface));
        material.SetTextureScale("_BaseMap", scale);
        material.SetFloat("_Smoothness", surface == Surface.Metal ? .31f : .19f);
        finishes.Add(key, material);
        return material;
    }

    private static Material StoreFinish(string key)
    {
        string folder = Quarto13StoreProps.Root + "/Slots";
        string path = folder + "/Acabamento_" + key + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Quarto13StoreProps.Root, "Slots");
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Texture2D SurfaceTexture(Surface surface)
    {
        string path = $"{Generated}/Acabamento_{surface}.asset";
        var saved = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (saved != null) return saved;

        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGB24, true)
        {
            name = $"Acabamento {surface}",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4
        };
        var pixels = new Color32[size * size];
        var random = new System.Random(108 + (int)surface);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float coarse = Mathf.PerlinNoise(x / 53f + 3, y / 51f + 11);
            float dust = Mathf.PerlinNoise(x / 13f + 23, y / 17f + 5);
            float grain = (float)random.NextDouble();
            var tint = SurfacePixel(surface, x, y, coarse, dust, grain);
            pixels[y * size + x] = tint;
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    private static Color SurfacePixel(Surface surface, int x, int y, float stain, float dust, float grain)
    {
        float wear = .75f + .21f * stain + .1f * dust + .045f * grain;
        switch (surface)
        {
            case Surface.Terrazzo:
                int a = x % 64;
                int b = y % 64;
                if (a < 2 || b < 2) return Hex("#3B4039") * wear;
                var tile = ((x / 64 + y / 64) & 1) == 0 ? Hex("#B4AF96") : Hex("#8D9286");
                if (a == 2 || b == 2) tile *= .76f;
                if (grain > .95f) tile *= grain > .985f ? 1.20f : .70f;
                return tile * wear;
            case Surface.Azulejo:
                bool joint = y % 64 < 2 || (x + (y / 64 % 2) * 32) % 64 < 2;
                return (joint ? Hex("#3D514A") : Hex("#82998B")) * wear;
            case Surface.Metal:
                return Hex("#89918B") * (wear - (x % 41 == 0 ? .08f : 0));
            default:
                return Color.Lerp(Hex("#A09B7D"), Hex("#D0C9AD"), stain) *
                    (wear - Mathf.Max(0, dust - .64f) * .42f);
        }
    }

    private void SurfacePanel(string name, Transform parent, Vector3 position, Vector2 size,
        Quaternion rotation, Surface surface)
    {
        var panel = Primitive(PrimitiveType.Quad, name, parent, position,
            new Vector3(size.x, size.y, 1), Finish(surface, size.x, size.y));
        panel.localRotation = rotation;
    }

    private void DressCorridorWalls(Transform corridor)
    {
        var smear = BloodMaterial("Sangue arrastado", 19);
        var spray = BloodMaterial("Sangue respingado", 47);
        BloodMark(corridor, -1, 5.48f, 1.71f, new Vector2(2.35f, 1.33f), smear);
        BloodMark(corridor, 1, 6.34f, 1.53f, new Vector2(1.50f, .96f), spray);
        BloodMark(corridor, 1, 19.36f, 1.65f, new Vector2(2.52f, 1.19f), smear);
        BloodMark(corridor, -1, 25.04f, 1.40f, new Vector2(1.84f, .77f), spray);
        BloodMark(corridor, 1, 35.29f, 1.76f, new Vector2(2.14f, 1.42f), spray);
        BloodMark(corridor, -1, 38.31f, 1.67f, new Vector2(2.46f, 1.23f), smear);
    }

    private static void BloodMark(Transform parent, int side, float z, float height, Vector2 size, Material material)
    {
        var mark = Primitive(PrimitiveType.Quad, material.name, parent, new Vector3(side * 1.707f, height, z),
            new Vector3(size.x, size.y, 1f), material);
        mark.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
        mark.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    private Material BloodMaterial(string name, int seed)
    {
        var material = Mat(name, "#FFFFFF");
        material.SetTexture("_BaseMap", BloodTexture(name, seed));
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_ZWrite", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetShaderPassEnabled("ShadowCaster", false);
        material.renderQueue = (int)RenderQueue.Transparent;
        return material;
    }

    private static Texture2D BloodTexture(string name, int seed)
    {
        string path = $"{Generated}/{name}.asset";
        var saved = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (saved != null) return saved;

        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear
        };
        var random = new System.Random(seed);
        bool dragged = seed == 19;
        float angle = dragged ? .18f : -.32f;
        float coreWidth = dragged ? .33f : .18f;
        float coreHeight = dragged ? .103f : .148f;
        var droplets = new Vector4[32];
        for (int i = 0; i < droplets.Length; i++)
        {
            float x = .13f + (float)random.NextDouble() * .75f;
            float y = .34f + (float)random.NextDouble() * .51f;
            float radius = .006f + Mathf.Pow((float)random.NextDouble(), 2.7f) * .045f;
            droplets[i] = new Vector4(x, y, radius, radius * (1.15f + .9f * (float)random.NextDouble()));
        }
        var trails = new Vector3[7];
        for (int i = 0; i < trails.Length; i++)
        {
            float x = .29f + i * .061f + (float)random.NextDouble() * .026f;
            float bottom = .10f + (float)random.NextDouble() * .31f;
            trails[i] = new Vector3(x, bottom, .003f + (float)random.NextDouble() * .012f);
        }

        var darkRed = Hex("#561E1A");
        var brightRed = Hex("#AF3528");
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = x / (size - 1f);
            float v = y / (size - 1f);
            float coarse = Mathf.PerlinNoise(u * 11f + seed, v * 13f + 2f);
            float fine = Mathf.PerlinNoise(u * 53f + 3f, v * 62f + seed);
            float skew = v - .62f - (u - .5f) * angle;
            float width = (u - .50f) / coreWidth;
            float height = skew / coreHeight;
            float core = 1f - width * width - height * height;
            float coverage = Mathf.SmoothStep(0f, 1f, (core + (coarse - .63f) * 1.65f) * 1.55f);
            foreach (var drop in droplets)
            {
                float dx = (u - drop.x) / drop.z;
                float dy = (v - drop.y) / drop.w;
                coverage = Mathf.Max(coverage, Mathf.Clamp01((1f - dx * dx - dy * dy + (fine - .5f) * .3f) * 1.4f) * .86f);
            }
            foreach (var trail in trails)
            {
                float top = .62f + (trail.x - .5f) * angle;
                if (v < trail.y || v > top) continue;
                float progress = (v - trail.y) / (top - trail.y);
                float radius = trail.z * (.52f + .48f * progress);
                float sway = (coarse - .5f) * .008f * (1f - progress);
                float line = 1f - Mathf.Abs(u - trail.x - sway) / radius;
                coverage = Mathf.Max(coverage, Mathf.Clamp01(line * 2f) * (.5f + fine * .42f));
            }
            var tint = Color.Lerp(darkRed, brightRed, Mathf.Clamp01(fine * .65f + coarse * .52f));
            tint.a = coverage * (.66f + .30f * fine);
            pixels[y * size + x] = tint;
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    private void ArchitecturalDetails(Transform reception, Transform corridor)
    {
        steel = Mat("Aço escurecido", "#485452");
        copper = Mat("Latão oxidado", "#826747");
        burgundy = Mat("Vinil bordô", "#483236");
        cream = Mat("Marfim de sinalização", "#E4DBB9", true);
        stripe = Mat("Faixa de emergência", "#864441", true);

        BuildReceptionInterior(reception);

        // Os adereços ficam encostados às paredes, com o eixo de teleporte livre.
        Wheelchair(corridor, new Vector3(-1.22f,0,5.94f), 12f);
        DrawerCart(corridor, new Vector3(1.21f,0,16.2f));
        Wheelchair(corridor, new Vector3(1.22f,0,27.14f), -13f);
        DrawerCart(corridor, new Vector3(-1.22f,0,36.04f));
        var exit = Node("Sinal de saída", corridor, new Vector3(0,2.67f,40.9f));
        Sign(exit, Vector3.zero, "ALA DE ISOLAMENTO", 1.31f, .22f, .24f);
        Box("Barra do sinal", exit, new Vector3(0,-.126f,-.032f), new Vector3(1.31f,.025f,.03f), stripe);
        for (int s = -1; s <= 1; s += 2)
        {
            Box("Eletroduto", corridor, new Vector3(s * 1.38f,2.87f,21f),
                new Vector3(.045f,.05f,41.74f), steel);
            for (int i = 1; i < 11; i++)
                Box("Abraçadeira", corridor, new Vector3(s * 1.38f,2.89f, i*3.75f),
                    new Vector3(.10f,.085f,.055f), copper);
        }
        for (int i = 0; i < 7; i++)
        {
            float z = 2.6f + i * 6.0f;
            CeilingFixture(corridor, new Vector3(0,2.91f,z), i is 1 or 5);
            if (i % 2 == 0) Vent(corridor, new Vector3(1.11f,2.972f,z + .82f));
        }
        FireCabinet(corridor, new Vector3(-1.64f,1.14f,14.66f), -90);
        FireCabinet(corridor, new Vector3(1.64f,1.14f,34.64f), 90);
    }

    private void BuildReceptionInterior(Transform reception)
    {
        var putty = Mat("Recepção • forro mineral", "#89918B");
        var frame = Mat("Recepção • caixilho", "#2D3437");
        var upholstery = Mat("Recepção • estofado da espera", "#415E58");
        var deepGlass = Mat("Recepção • vidro fumê", "#263D44");
        deepGlass.SetFloat("_Smoothness", .62f);
        var aisle = Mat("Recepção • piso da entrada", "#575F5C");
        for (int side = -1; side <= 1; side += 2)
        {
            SurfacePanel("Faixa de azulejo", reception, new Vector3(side * 3.88f, .53f, 5),
                new Vector2(9.75f, 1.06f), Quaternion.Euler(0, side * 90, 0), Surface.Azulejo);
            Box("Rodapé do saguão", reception, new Vector3(side * 3.86f, .06f, 5),
                new Vector3(.065f, .12f, 9.7f), rubber);
        }
        SurfacePanel("Piso de granilite da recepção", reception, new Vector3(0,.006f,5),
            new Vector2(7.9f,9.8f), Quaternion.Euler(90,0,0), Surface.Terrazzo);
        Box("Passadeira de entrada", reception, new Vector3(.80f, .018f, 2.0f), new Vector3(2.12f,.018f,2.65f), aisle);
        Box("Faixa de circulação", reception, new Vector3(.85f, .015f, 7.42f), new Vector3(.035f,.010f,4.65f), ivory);
        Box("Forro rebaixado", reception, new Vector3(0,3.13f,5), new Vector3(7.64f,.08f,9.60f), putty);
        for (int i = -3; i <= 3; i++)
            Box("Perfil longitudinal do forro", reception, new Vector3(i * 1.08f,3.08f,5), new Vector3(.025f,.022f,9.6f), frame);
        for (int i = 1; i < 9; i++)
            Box("Perfil transversal do forro", reception, new Vector3(0,3.08f,.20f + i * 1.07f), new Vector3(7.64f,.022f,.025f), frame);

        Box("Marquise de atendimento", reception, new Vector3(-1.40f,2.86f,5.65f), new Vector3(3.62f,.31f,1.32f), frame);
        Box("Difusor sobre o balcão", reception, new Vector3(-.97f,2.697f,5.32f), new Vector3(1.58f,.021f,.22f), cream);
        var receptionSign = Node("Letreiro da recepção", reception, new Vector3(-1.40f,2.86f,4.97f));
        Sign(receptionSign, Vector3.zero, "<b>RECEPÇÃO</b>   ·   PLANTÃO NOTURNO", 3.15f,.25f,.24f);
        CeilingFixture(reception, new Vector3(1.96f,3.0f,6.95f), false);
        Terminal(reception, new Vector3(-2.05f, 1.095f, 5.76f));
        Box("Prancheta", reception, new Vector3(-1.43f,1.105f,5.49f), new Vector3(.30f,.026f,.43f), copper);
        Box("Ficha do plantão", reception, new Vector3(-1.43f,1.123f,5.48f), new Vector3(.26f,.010f,.35f), paper);
        Box("Prendedor", reception, new Vector3(-1.43f,1.138f,5.62f), new Vector3(.13f,.029f,.049f), steel);

        var waiting = Node("Sala de espera", reception, new Vector3(2.12f,0,6.92f));
        Box("Longarina", waiting, new Vector3(0,.38f,-.02f), new Vector3(2.50f,.105f,.13f), steel);
        for (int i = -1; i <= 1; i++)
        {
            float x = i * .81f;
            Box("Assento estofado", waiting, new Vector3(x,.483f,0), new Vector3(.69f,.12f,.56f), upholstery);
            Box("Encosto estofado", waiting, new Vector3(x,.76f,.25f), new Vector3(.68f,.49f,.083f), upholstery)
                .localRotation = Quaternion.Euler(8,0,0);
            Box("Apoio do assento", waiting, new Vector3(x,.22f,.02f), new Vector3(.11f,.39f,.38f), steel);
        }
        var seat = Node("Pose sentada", waiting, new Vector3(0,.63f,-.205f));
        seat.localRotation = Quaternion.Euler(0,169,0);
        MountFreeprop(Carla, seat, Vector3.zero, new Vector3(.50f,1.30f,.72f),
            "_dif", "_norm", "seated.fbx", true);
        Wheelchair(reception, new Vector3(2.97f,0,8.38f), -22);
        DrawerCart(reception, new Vector3(-2.93f,0,8.45f));

        var portal = Node("Portas de vidro da internação", reception, new Vector3(1.74f,0,9.79f));
        Box("Caixilho externo", portal, new Vector3(0,1.18f,0), new Vector3(2.52f,2.36f,.16f), frame);
        for (int i = -1; i <= 1; i += 2)
        {
            Box("Folha de vidro", portal, new Vector3(i * .588f,1.15f,-.089f), new Vector3(1.11f,2.17f,.022f), deepGlass);
            Box("Faixa fosca", portal, new Vector3(i * .588f,1.33f,-.106f), new Vector3(1.11f,.17f,.013f), upholstery);
            Box("Puxador vertical", portal, new Vector3(i * .17f,1.12f,-.148f), new Vector3(.045f,.33f,.066f), steel);
        }
        Sign(portal, new Vector3(0,2.57f,-.10f), "ALA DE INTERNAÇÃO", 2.47f,.31f,.29f);
        Sign(reception, new Vector3(-1.48f,2.33f,9.78f), "<b>HOSPITAL SÃO GABRIEL</b>\nVISITAS E INFORMAÇÕES", 2.82f,.59f,.35f);
        Sign(reception, new Vector3(-1.48f,1.55f,9.77f), "TÉRREO  /  RECEPÇÃO\n1º ANDAR  /  INTERNAÇÃO", 1.60f,.56f,.24f);
    }

    private void Terminal(Transform parent, Vector3 position)
    {
        var terminal = Node("Terminal de plantão", parent, position);
        terminal.localRotation = Quaternion.Euler(0, -13, 0);
        Box("Pé do monitor", terminal, new Vector3(0,.03f,0), new Vector3(.32f,.06f,.23f), steel);
        Box("Coluna", terminal, new Vector3(0,.13f,.018f), new Vector3(.082f,.18f,.085f), steel);
        Box("Carcaça CRT", terminal, new Vector3(0,.30f,.023f), new Vector3(.44f,.31f,.33f), Finish(Surface.Metal,.44f,.31f));
        Box("Moldura", terminal, new Vector3(0,.30f,-.154f), new Vector3(.39f,.27f,.036f), dark);
        Box("Vidro", terminal, new Vector3(-.029f,.314f,-.177f), new Vector3(.29f,.204f,.015f), glass);
        Box("Indicador", terminal, new Vector3(.149f,.235f,-.176f), new Vector3(.023f,.012f,.017f), amber);
    }

    private void CeilingFixture(Transform parent, Vector3 pos, bool warm)
    {
        var fixture = Node("Luminária fluorescente", parent, pos);
        if (storeProps?.MountLamp(fixture) != null) return;
        Box("Corpo metálico", fixture, Vector3.zero, new Vector3(.54f,.11f,1.14f), steel);
        Box("Rebaixo", fixture, Vector3.down * .062f, new Vector3(.47f,.022f,1.02f), glass);
        foreach (float side in new[] { -.125f, .125f })
            Box("Tubo", fixture, new Vector3(side,-.082f,0), new Vector3(.061f,.025f,.93f), warm ? amber : cream);
        for (int i = -3; i <= 3; i++)
            Box("Grade", fixture, new Vector3(0,-.103f,i*.132f), new Vector3(.48f,.017f,.019f), steel);
    }

    private void Vent(Transform parent, Vector3 pos)
    {
        var vent = Node("Difusor de ventilação", parent, pos);
        Box("Moldura", vent, Vector3.zero, new Vector3(.44f,.047f,.63f), steel);
        Box("Cavidade", vent, Vector3.down * .027f, new Vector3(.37f,.012f,.55f), dark);
        for (int i = -4; i <= 4; i++)
        {
            var louver = Box("Aleta", vent, new Vector3(0,-.041f,i*.054f),
                new Vector3(.37f,.011f,.035f), ivory);
            louver.localRotation = Quaternion.Euler(18f,0,0);
        }
    }

    private void Wheelchair(Transform parent, Vector3 position, float angle)
    {
        var chair = Node("Cadeira de rodas", parent, position);
        chair.localRotation = Quaternion.Euler(0,angle,0);
        if (MountFreeprop("vintage-wheelchair", chair, Vector3.up * .49f,
            new Vector3(.66f,.98f,.92f), "Albedo", "Normal") != null) return;
        Box("Almofada", chair, new Vector3(0,.51f,.045f), new Vector3(.43f,.075f,.43f), burgundy);
        Box("Encosto", chair, new Vector3(0,.74f,.25f), new Vector3(.44f,.43f,.06f), burgundy);
        for (int s = -1; s <= 1; s += 2)
        {
            var axle = new Vector3(s*.28f,.305f,.17f);
            Wheel(chair, axle, .59f, .052f);
            Wheel(chair, new Vector3(s*.235f,.085f,-.257f), .16f, .045f);
            Stick("Braço estrutural", chair, new Vector3(s*.224f,.1f,-.27f),
                new Vector3(s*.224f,.9f,.25f), .035f, steel);
            Stick("Apoio de braço", chair, new Vector3(s*.24f,.66f,-.16f),
                new Vector3(s*.24f,.66f,.24f), .046f, rubber);
            Box("Apoio de pé", chair, new Vector3(s*.125f,.15f,-.34f),
                new Vector3(.15f,.038f,.16f), steel);
        }
    }

    private void Wheel(Transform parent, Vector3 position, float diameter, float thickness)
    {
        var tire = Primitive(PrimitiveType.Cylinder, "Pneu", parent, position,
            new Vector3(diameter,thickness*.5f,diameter), rubber);
        tire.localRotation = Quaternion.Euler(0,0,90f);
        int side = position.x < 0 ? -1 : 1;
        var hub = Primitive(PrimitiveType.Cylinder, "Calota", parent, position + new Vector3(side * thickness * .51f,0,0),
            new Vector3(diameter*.75f,.006f,diameter*.75f), steel);
        hub.localRotation = tire.localRotation;
        Ball("Miolo", parent, position + new Vector3(side * thickness*.68f,0,0),
            new Vector3(.044f,diameter*.22f,diameter*.22f), ivory);
    }

    private void DrawerCart(Transform parent, Vector3 position)
    {
        var cart = Node("Carrinho de curativos", parent, position);
        if (MountFreeprop("medical-cart", cart, Vector3.up * .44f,
            new Vector3(.72f,.88f,.53f), "BaseColor", "Normal") != null) return;
        Box("Bancada inox", cart, new Vector3(0,.86f,0), new Vector3(.51f,.055f,.63f), steel);
        Box("Corpo", cart, new Vector3(0,.58f,.025f), new Vector3(.43f,.47f,.52f), trim);
        for (int i = 0; i < 3; i++)
        {
            Box("Gaveta", cart, new Vector3(0,.445f + i*.144f,-.249f),
                new Vector3(.41f,.118f,.038f), Finish(Surface.Metal,.41f,.12f));
            Box("Puxador", cart, new Vector3(0,.45f + i*.144f,-.278f),
                new Vector3(.14f,.027f,.045f), rubber);
        }
        foreach (float x in new[] { -.196f, .196f })
        foreach (float z in new[] { -.223f, .223f })
        {
            Box("Pé", cart, new Vector3(x,.19f,z), new Vector3(.041f,.32f,.04f), steel);
            Ball("Rodízio", cart, new Vector3(x,.052f,z), new Vector3(.055f,.10f,.10f), rubber);
        }
        Box("Cuba metálica", cart, new Vector3(-.064f,.912f,0), new Vector3(.28f,.04f,.20f), steel);
        Box("Gaze dobrada", cart, new Vector3(-.055f,.945f,.013f), new Vector3(.11f,.029f,.13f), paper);
    }

    private void FireCabinet(Transform parent, Vector3 position, float angle)
    {
        var cabinet = Node("Armário de incêndio", parent, position);
        cabinet.localRotation = Quaternion.Euler(0,angle,0);
        Box("Chapa", cabinet, Vector3.zero, new Vector3(.38f,.55f,.14f), burgundy);
        Box("Vidro", cabinet, new Vector3(0,.025f,-.077f), new Vector3(.25f,.35f,.014f), glass);
        Box("Extintor", cabinet, new Vector3(0,-.053f,-.088f), new Vector3(.105f,.205f,.012f), stripe);
        Label("Identificação", cabinet, new Vector3(0,.245f,-.083f), "INCÊNDIO", .105f, Color.white);
    }

    private Material OverlayMat(string name, Color tint, int queue)
    {
        var material = Mat(name, "#FFFFFF", true);
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_Surface", 1);
        material.SetFloat("_ZWrite", 0);
        material.SetFloat("_ZTest", (float)CompareFunction.Always);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = queue;
        EditorUtility.SetDirty(material);
        return material;
    }

    private void MessagePanel(Camera camera, VRGazeInteractor interactor)
    {
        var panel = Node("Placa de mensagens 3D", camera.transform, new Vector3(0,.68f,2f));
        var ink = OverlayMat("Placa • Fundo", new Color(.025f,.062f,.067f,.94f), 3950);
        var line = OverlayMat("Placa • Friso", Hex("#BF9961"), 3960);
        Primitive(PrimitiveType.Quad, "Fundo", panel, Vector3.zero, new Vector3(2.06f,.53f,1), ink);
        Primitive(PrimitiveType.Quad, "Friso", panel, new Vector3(0,.258f,-.003f),
            new Vector3(2.06f,.012f,1), line);
        caption = Label("Mensagem 3D", panel, Vector3.back*.007f, "", .106f, Hex("#EEE4CA"));
        caption.fontSharedMaterial = CaptionMaterial();
        caption.fontWeight = FontWeight.Medium;
        caption.enableAutoSizing = true;
        caption.fontSizeMin = .79f;
        caption.fontSizeMax = 1.06f;
        caption.lineSpacing = 1f;
        caption.rectTransform.sizeDelta = new Vector2(1.86f,.44f);
        caption.textWrappingMode = TextWrappingModes.Normal;
        caption.overflowMode = TextOverflowModes.Overflow;
        interactor.messagePanel = panel.gameObject;
        panel.gameObject.SetActive(false);
    }
}
