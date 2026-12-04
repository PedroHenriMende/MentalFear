using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal sealed class Quarto13StoreProps
{
    public const string Root = "Assets/Quarto13Store";
    private const string Slots = Root + "/Slots/";
    public const string ScenePath = Root + "/Quarto13_AssetStore.unity";
    public const string PreviewPath = Root + "/Quarto13_AssetStore_Preview.unity";

    private readonly GameObject bed;
    private readonly GameObject television;
    private readonly GameObject medicalBox;
    private readonly GameObject clown;
    private readonly GameObject dummy;
    private readonly GameObject door;
    private readonly GameObject lamp;
    public bool HasBathroom => Load("PiaSanitario") != null;
    public const string FlashlightCookiePath = Root + "/Vendors/Flashlight/Textures/Flashlight_Cookie.png";
    public Texture2D FlashlightCookie => AssetDatabase.LoadAssetAtPath<Texture2D>(FlashlightCookiePath);
    internal const string HospitalTextures = Root + "/Vendors/Dnk_Dev/HospitalHorrorPack/Textures/";
    internal const string ParanormalClip = Root + "/Vendors/Paranormal Horror Music Pack Vol 1 - Exploration - Unity/Explore_Corridor_Loop.wav";
    internal const string CircusClip = Root + "/Vendors/Run Pack/Circus Madness.wav";
    public AudioClip ChaseMusic { get; }
    public AudioClip CorridorMusic { get; }
    public bool HasTelevision => television != null;

    public Quarto13StoreProps()
    {
        bed = Load("Cama");
        television = Load("Televisao");
        medicalBox = Load("CaixaMedica");
        clown = Load("Palhaco");
        dummy = Load("Manequim");
        door = Load("Porta");
        lamp = Load("Luminaria");
        ChaseMusic = LoadAudio("Tensao") ?? AssetDatabase.LoadAssetAtPath<AudioClip>(CircusClip);
        CorridorMusic = LoadAudio("AmbienteCorredor") ?? AssetDatabase.LoadAssetAtPath<AudioClip>(ParanormalClip);
    }

    private static AudioClip LoadAudio(string name)
    {
        string folder = Slots.TrimEnd('/');
        if (!AssetDatabase.IsValidFolder(folder)) return null;
        return AssetDatabase.FindAssets(name + " t:AudioClip", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => System.IO.Path.GetFileNameWithoutExtension(path) == name)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).FirstOrDefault();
    }

    public bool MountBed(Transform parent) => bed != null &&
        Mount(bed, parent, new Vector3(0, .39f, 0), new Vector3(.83f, .78f, 1.91f)) != null;

    public static bool MountPatient(Transform parent)
    {
        var body = Load("PacienteQuarto13");
        return body != null && Mount(body, parent, new Vector3(0,.12f,0), new Vector3(.55f,.26f,1.70f)) != null;
    }

    public void MountMedicalBox(Transform parent, Vector3 center)
    {
        if (medicalBox != null)
            Mount(medicalBox, parent, center, new Vector3(.44f, .28f, .31f));
    }

    public Transform MountClown(Transform parent) => MountFigure(clown, parent, Vector3.zero, 1.78f);
    public Transform MountDummy(Transform parent) => MountFigure(dummy, parent, new Vector3(.44f, 0, .9f), 1.74f);
    public Transform MountDoor(Transform parent) => door == null ? null :
        Mount(door, parent, new Vector3(.62f, 1.08f, 0), new Vector3(1.24f, 2.16f, .12f));
    public Transform MountLamp(Transform parent) => lamp == null ? null :
        Mount(lamp, parent, Vector3.zero, new Vector3(.54f, .15f, 1.14f));

    public void DecoratePediatrics(Transform room)
    {
        MountDecoration("CadeiraPediatria", room, new Vector3(-1.18f, .42f, 2.85f), new Vector3(.50f, .84f, .53f), 23);
        MountDecoration("CadeiraPediatria", room, new Vector3(1.20f, .42f, 3.18f), new Vector3(.50f, .84f, .53f), -37);
        MountDecoration("ArmarioPediatria", room, new Vector3(1.48f, .94f, 2.43f), new Vector3(.72f, 1.88f, .46f), -90);
        MountDecoration("ForroCaido", room, new Vector3(-1.38f, .09f, 3.23f), new Vector3(.74f, .18f, .80f), -22);
    }

    public void DecorateMorgue(Transform room)
    {
        MountDecoration("ArmarioIndustrial", room, new Vector3(1.46f, .90f, 2.88f), new Vector3(.61f, 1.80f, .48f), -22);
        MountDecoration("CaixaEletrica", room, new Vector3(-1.80f, 1.55f, 1.15f), new Vector3(.50f, .67f, .20f), 90);
        MountDecoration("EntulhoIndustrial", room, new Vector3(1.36f, .09f, 1.15f), new Vector3(.67f, .18f, .82f), 12);
        MountDecoration("MacaNecro", room, new Vector3(-1.13f, .43f, 2.77f), new Vector3(.76f, .86f, 1.92f), -19);
    }

    public void DecorateBathroom(Transform room)
    {
        MountDecoration("PiaSanitario", room, new Vector3(-1.17f, .59f, 2.13f), new Vector3(.72f, 1.18f, .51f), 24);
        MountDecoration("VasoSanitario", room, new Vector3(.72f, .43f, 2.98f), new Vector3(.52f, .86f, .71f), 180);
        MountDecoration("BanheiraSanitario", room, new Vector3(1.22f, .35f, 1.77f), new Vector3(.77f, .70f, 1.63f), 0);
        MountDecoration("PrateleiraSanitario", room, new Vector3(-1.1f, 1.34f, 3.60f), new Vector3(.64f, 2.10f, .31f), 0);
    }

    private static void MountDecoration(string name, Transform parent, Vector3 center, Vector3 size, float yaw)
    {
        var model = Load(name);
        if (model == null) return;
        var pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.SetLocalPositionAndRotation(center, Quaternion.Euler(0, yaw, 0));
        Mount(model, pivot, Vector3.zero, size);
    }

    public Texture2D WallFinish => AssetDatabase.LoadAssetAtPath<Texture2D>(HospitalTextures + "T_Walllime01_C.TGA");
    public Texture2D TileFinish => AssetDatabase.LoadAssetAtPath<Texture2D>(HospitalTextures + "T_Tile01_C.tga");

    private static Transform MountFigure(GameObject model, Transform parent, Vector3 feet, float height) =>
        model == null ? null : Mount(model, parent, feet + Vector3.up * (height * .5f),
            Vector3.one * height, fitByHeight: true);

    public Transform MountTelevision(Transform parent)
    {
        var model = Mount(television, parent, new Vector3(0, 1.29f, 1.29f),
            new Vector3(1.17f, .76f, .65f));
        return System.Array.Find(model.GetComponentsInChildren<Transform>(true),
            child => child.name == "TelaFX");
    }

    private static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(Slots + name + ".prefab");

    internal static Transform Mount(GameObject model, Transform parent, Vector3 center, Vector3 size,
        bool fitByHeight = false)
    {
        var mount = new GameObject(model.name + " (Asset Store)").transform;
        mount.SetParent(parent, false);
        var clone = UnityEngine.Object.Instantiate(model, mount, false);
        foreach (var collider in clone.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
        foreach (var collider in clone.GetComponentsInChildren<Collider2D>(true))
            collider.enabled = false;
        foreach (var body in clone.GetComponentsInChildren<Rigidbody>(true))
            body.isKinematic = true;
        foreach (var animator in clone.GetComponentsInChildren<Animator>(true))
            animator.applyRootMotion = false;
        foreach (var light in clone.GetComponentsInChildren<Light>(true))
            light.enabled = false;
        foreach (var node in clone.GetComponentsInChildren<Transform>(true))
            node.gameObject.layer = 0;

        Bounds bounds = VisualBounds(clone, mount);
        Vector3 extents = bounds.size;
        if (extents.x < .001f || extents.y < .001f || extents.z < .001f)
            throw new InvalidOperationException(model.name + ": verifique a malha do prefab.");
        mount.localScale = fitByHeight ? Vector3.one * (size.y / extents.y)
            : new Vector3(size.x / extents.x, size.y / extents.y, size.z / extents.z);
        mount.localPosition = center - Vector3.Scale(bounds.center, mount.localScale);
        return mount;
    }

    private static Bounds VisualBounds(GameObject model, Transform mount)
    {
        var renderers = model.GetComponentsInChildren<Renderer>()
            .Where(renderer => renderer is MeshRenderer or SkinnedMeshRenderer).ToArray();
        if (renderers.Length == 0)
            throw new InvalidOperationException(model.name + ": use um prefab com uma malha visível.");
        Bounds result = new Bounds();
        bool initialized = false;
        foreach (var renderer in renderers)
        {
            var toMount = mount.worldToLocalMatrix * renderer.localToWorldMatrix;
            var local = renderer.localBounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var point = new Vector3((corner & 1) == 0 ? local.min.x : local.max.x,
                    (corner & 2) == 0 ? local.min.y : local.max.y,
                    (corner & 4) == 0 ? local.min.z : local.max.z);
                point = toMount.MultiplyPoint3x4(point);
                if (initialized) result.Encapsulate(point);
                else
                {
                    result = new Bounds(point, Vector3.zero);
                    initialized = true;
                }
            }
        }
        return result;
    }
}
