using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class Quarto13StoreInstall
{
    private const string Root = Quarto13StoreProps.Root;
    private const string Slots = Root + "/Slots/";
    private const string Hospital = Root + "/Vendors/Dnk_Dev/HospitalHorrorPack/Prefab/";
    private const string Clown = Root + "/Vendors/True_Horror/True_Clown/";
    private const string Dummy = Root + "/Vendors/True_Horror/True_Dummy/";
    private const string Mutant = Root + "/Vendors/Mutant1/";
    private const string Factory = Root + "/Vendors/TirgamesAssets/Factory/";
    private const string School = Root + "/Vendors/RetroStyleGames/HorrorSchool/";
    private static readonly string Work = Path.GetFullPath("../../work/quarto13-capture");
    private const string Bathroom = Root + "/Vendors/BathroomPack/";
    private const string Mortuary = Root + "/Vendors/DeadBody LITE/";
    private static readonly string Request = Path.Combine(Work, "install-refinement.request");
    private static readonly string Status = Path.Combine(Work, "install-refinement.status");

    static Quarto13StoreInstall() => EditorApplication.update += CheckRequest;

    private static void CheckRequest()
    {
        if (Application.isBatchMode || !File.Exists(Request) || EditorApplication.isCompiling ||
            EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
        {
            if (!File.Exists(Status)) File.WriteAllText(Status, "Salve a cena aberta para iniciar a importação.");
            return;
        }
        File.Delete(Request);
        try
        {
            File.WriteAllText(Status, "Importando assets e montando os prefabs.");
            PrepareSlots();
            Quarto13Scene.GenerateStorePreview();
            Quarto13Scene.GenerateStore();
            VerifyScene();
            CaptureReceptionPreview();
            File.WriteAllText(Status, "Cenas verificadas. Compilando APK Cardboard.");
            Quarto13Android.BuildStoreApk();
            File.WriteAllText(Status, "APK COM ASSETS PRONTO");
            File.WriteAllText(Path.Combine(Work, "test-refinement.request"), string.Empty);
            EditorSceneManager.OpenScene(Quarto13StoreProps.ScenePath);
        }
        catch (Exception error)
        {
            File.WriteAllText(Status, error.ToString());
            Debug.LogException(error);
        }
    }

    private static void CaptureReceptionPreview()
    {
        var camera = Camera.main;
        if (camera == null) return;
        RenderTexture target = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            camera.SubmitRenderRequest(new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            File.WriteAllBytes(Path.Combine(Work, "Quarto13_Recepcao.png"), pixels.EncodeToPNG());
        }
        catch (Exception error) { Debug.LogWarning("Prévia da recepção indisponível: " + error.Message); }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }

    [MenuItem("Quarto 13/Asset Store/Preparar Hospital e Palhaço")]
    private static void PrepareSlots()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if (!AssetDatabase.IsValidFolder(Slots.TrimEnd('/'))) AssetDatabase.CreateFolder(Root, "Slots");
        SaveSlot("Cama", Hospital + "P_Bed_01.prefab");
        SaveSlot("CaixaMedica", Hospital + "P_Med_box_01.prefab");
        SaveSlot("Porta", Hospital + "P_Door_01_.prefab");
        SaveSlot("Luminaria", Hospital + "P_Lamp.prefab");
        var skin = FigureMaterial("PalhacoPele", Clown + "Materials/true_clown_diffuse1.png",
            Clown + "Materials/true_clown_normals.png", Color.white);
        var teeth = FigureMaterial("PalhacoDentes", null, null, new Color(.79f, .73f, .62f));
        SaveSlot("Palhaco", Clown + "true_clown.fbx", model =>
        {
            model.localRotation *= Quaternion.Euler(0, 180, 0);
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.sharedMaterials = renderer.sharedMaterials.Select(material =>
                    material != null && material.name.IndexOf("teeth", StringComparison.OrdinalIgnoreCase) >= 0
                        ? teeth : skin).ToArray();
        });
        PrepareClownAnimation();
        PrepareFigure("Manequim", Dummy + "dummy.fbx", Dummy + "Materials/dummy_diffuse1.png",
            Dummy + "Materials/dummy_normals.png");
        PrepareFigure("Mutante", Mutant + "Prefab/Mutated1.prefab", Mutant + "Textures/Mutant1_BaseColor.png",
            Mutant + "Textures/Mutant1_Normal.png");
        PrepareDecor();
        PrepareRefinement();
        AssetDatabase.SaveAssets();
    }

    private static void PrepareRefinement()
    {
        // O pacote grava este mapa em luminância com um importador de uma versão antiga do Unity.
        if (AssetImporter.GetAtPath(Quarto13StoreProps.FlashlightCookiePath) is TextureImporter beam &&
            (beam.textureType != TextureImporterType.Default || beam.sRGBTexture ||
             beam.wrapMode != TextureWrapMode.Clamp))
        {
            beam.textureType = TextureImporterType.Default;
            beam.sRGBTexture = false;
            beam.wrapMode = TextureWrapMode.Clamp;
            beam.SaveAndReimport();
        }
        BathroomSlot("PiaSanitario", "Sink", "Sink", "Sink_DefaultMaterial");
        BathroomSlot("VasoSanitario", "Toilet", "Toilet", "Toilet_DefaultMaterial");
        BathroomSlot("BanheiraSanitario", "Bathtub", "Bathtub", "Bathtub_DefaultMaterial");
        BathroomSlot("PrateleiraSanitario", "Shelf", "Shelf", "Shelf_Material _61");

        string body = Mortuary + "Prefabs/Bed_&_Body/Bed_Body (1).prefab";
        if (!File.Exists(body)) return;
        string textures = Mortuary + "Textures/";
        var sheet = FigureMaterial("MacaNecroAcabamento",
            textures + "Bed/S2/Bed_Checker_AlbedoTransparency.png",
            textures + "Bed/S2/Bed_Checker_Normal.png", Color.white);
        var skin = FigureMaterial("CorpoNecroPele",
            textures + "Body/S6/Deadbody_DBody_AlbedoTransparency.png",
            textures + "Body/S1/Deadbody_DBody_Normal.png", Color.white);
        ApplyMetallicMap(sheet, textures + "Bed/S2/Bed_Checker_MetallicSmoothness.png");
        SaveSlot("PacienteQuarto13", Mortuary + "Meshes/Bdy.fbx", model =>
        {
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => skin).ToArray();
        });
        SaveSlot("MacaNecro", body, model =>
        {
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials = renderer.sharedMaterials.Select(previous =>
                    previous != null && previous.name.StartsWith("Body", StringComparison.OrdinalIgnoreCase)
                        ? skin : sheet).ToArray();
        });
    }

    private static void BathroomSlot(string name, string prefab, string folder, string texture)
    {
        string prefix = Bathroom + "Textures/" + folder + "/" + texture;
        DecorSlot(name, Bathroom + "Prefabs/" + prefab + ".prefab",
            prefix + "_AlbedoTransparency.png", prefix + "_Normal.png");
        var surface = AssetDatabase.LoadAssetAtPath<Material>(Slots + name + "Acabamento.mat");
        if (surface != null) ApplyMetallicMap(surface, prefix + "_MetallicSmoothness.png");
    }

    private static void ApplyMetallicMap(Material surface, string path)
    {
        if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.sRGBTexture)
        {
            importer.sRGBTexture = false;
            importer.SaveAndReimport();
        }
        surface.SetTexture("_MetallicGlossMap", LoadTexture(path));
        surface.SetFloat("_Smoothness", .48f);
        surface.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(surface);
    }

    private static void PrepareDecor()
    {
        DecorSlot("ArmarioIndustrial", Factory + "Models/MetalCabinet01.FBX", Factory + "Textures/MetalCabinet01.png", Factory + "Textures/MetalCabinet01NM.png");
        DecorSlot("CaixaEletrica", Factory + "Models/PowerBox01.FBX", Factory + "Textures/PowerBox01_1.png", Factory + "Textures/PowerBox01_1_NM.png");
        DecorSlot("EntulhoIndustrial", Factory + "Models/Debris01_3.FBX", Factory + "Textures/Debris01.png", Factory + "Textures/Debris01NM.png");
        DecorSlot("CadeiraPediatria", School + "Furniture/Prefabs/P_RSG_StudentChair.prefab", School + "Furniture/Textures/T_RSG_StudentChair_BC.png", School + "Furniture/Textures/T_RSG_StudentChair_N.png");
        DecorSlot("ArmarioPediatria", School + "Corridor/Prefabs/P_RSG_DoubleTierLocker.prefab", School + "Corridor/Textures/T_RSG_DoubleTierLocker_BC.png", School + "Corridor/Textures/T_RSG_DoubleTierLocker_N.png");
        DecorSlot("ForroCaido", School + "Damaged/Prefabs/P_RSG_CeilingRubble.prefab", School + "Architecture/Textures/T_RSG_CeilingTile_BC.png", School + "Architecture/Textures/T_RSG_CeilingTile_N.png",
            School + "Shared/Textures/T_RSG_Shared_Plaster_BC.png", School + "Shared/Textures/T_RSG_Shared_Plaster_N.png");
    }

    private static void DecorSlot(string name, string source, string diffuse, string normal, string extraDiffuse = null, string extraNormal = null)
    {
        if (!File.Exists(source)) return;
        var material = FigureMaterial(name + "Acabamento", diffuse, normal, Color.white);
        var plaster = extraDiffuse == null ? null : FigureMaterial(name + "Reboco", extraDiffuse, extraNormal, Color.white);
        SaveSlot(name, source, model =>
        {
            foreach (var mesh in model.GetComponentsInChildren<MeshRenderer>(true))
                mesh.sharedMaterials = mesh.sharedMaterials.Select(previous =>
                    plaster != null && previous != null && previous.name.Contains("Plaster") ? plaster : material).ToArray();
        });
    }

    private static void PrepareFigure(string name, string modelPath, string diffuse, string normal)
    {
        if (!File.Exists(modelPath)) return;
        var surface = FigureMaterial(name + "Pele", diffuse, normal, Color.white);
        SaveSlot(name, modelPath, model =>
        {
            model.localRotation *= Quaternion.Euler(0, 180, 0);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                if (renderer is MeshRenderer or SkinnedMeshRenderer)
                    renderer.sharedMaterials = Enumerable.Repeat(surface, Mathf.Max(1, renderer.sharedMaterials.Length)).ToArray();
        });
    }

    private static void PrepareClownAnimation()
    {
        const string slot = Slots + "Palhaco.prefab";
        const string controllerPath = Slots + "PalhacoAtaque.controller";
        string attackPath = Clown + "Animations/TC_attack1.fbx";
        if (!File.Exists(attackPath)) return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(slot).GetComponentInChildren<Animator>()?.runtimeAnimatorController != null)
            return;
        AssetDatabase.ImportAsset(Clown + "true_clown.fbx", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.ImportAsset(attackPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var attack = AssetDatabase.LoadAllAssetsAtPath(attackPath).OfType<AnimationClip>()
            .FirstOrDefault(clip => clip.humanMotion && !clip.name.StartsWith("__", StringComparison.Ordinal));
        if (attack == null) { Debug.LogWarning("O FBX de ataque não disponibilizou um clipe humanoide."); return; }
        var holder = PrefabUtility.LoadPrefabContents(slot);
        try
        {
            var animator = holder.GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null)
            {
                Debug.LogWarning("O modelo do palhaço não disponibilizou um avatar para a animação de ataque.");
                return;
            }
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)
                ?? AnimatorController.CreateAnimatorControllerAtPathWithClip(controllerPath, attack);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.SaveAsPrefabAsset(holder, slot);
        }
        finally { PrefabUtility.UnloadPrefabContents(holder); }
    }

    private static void SaveSlot(string name, string source, Action<Transform> configure = null)
    {
        string destination = Slots + name + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(destination) != null) return;
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(source);
        if (asset == null) throw new InvalidOperationException("Modelo ausente: " + source);
        var holder = new GameObject(name);
        try
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, holder.transform);
            configure?.Invoke(model.transform);
            if (PrefabUtility.SaveAsPrefabAsset(holder, destination) == null)
                throw new InvalidOperationException("Falha ao salvar " + destination);
        }
        finally { UnityEngine.Object.DestroyImmediate(holder); }
    }

    private static Material FigureMaterial(string name, string diffuse, string normal, Color color)
    {
        string path = Slots + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
        if (diffuse != null) material.SetTexture("_BaseMap", LoadTexture(diffuse));
        if (normal != null)
        {
            if (AssetImporter.GetAtPath(normal) is TextureImporter importer &&
                importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            material.SetTexture("_BumpMap", LoadTexture(normal));
            material.EnableKeyword("_NORMALMAP");
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Texture2D LoadTexture(string name) =>
        AssetDatabase.LoadAssetAtPath<Texture2D>(name)
        ?? throw new InvalidOperationException("Textura ausente: " + name);

    private static void VerifyScene()
    {
        var scene = EditorSceneManager.OpenScene(Quarto13StoreProps.ScenePath);
        var transforms = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var bell = transforms.Select(item => item.GetComponent<IntroSequence>()).FirstOrDefault(item => item != null);
        var flow = transforms.Select(item => item.GetComponent<VRGazeInteractor>()).FirstOrDefault(item => item != null);
        if (bell == null || flow == null || bell.GetComponent<Collider>() == null ||
            Vector3.Distance(flow.transform.position, bell.transform.position) > flow.reach ||
            !transforms.Any(item => item.name == "Balcão em L") ||
            !transforms.Any(item => item.name == "Sala de espera"))
            throw new InvalidOperationException("Recepção nova ou campainha interativa fora do alcance.");
        if (bell.corridorFlashlight == null || bell.corridorFlashlight.enabled ||
            bell.corridorFlashlight.type != LightType.Spot || bell.corridorFlashlight.cookie == null)
            throw new InvalidOperationException("Lanterna do corredor sem foco ou textura de feixe.");
        var renderers = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Renderer>(true)).ToArray();
        if (!renderers.OfType<SkinnedMeshRenderer>().Any(r => r.sharedMesh != null &&
            r.sharedMaterials.Any(m => m != null && m.name == "PalhacoPele")))
            throw new InvalidOperationException("A cena não contém o palhaço da Asset Store com material URP.");
        var licensed = renderers.Where(renderer => renderer.sharedMaterials.Any(material => material != null &&
            AssetDatabase.GetAssetPath(material).StartsWith(Root + "/", StringComparison.Ordinal))).ToArray();
        if (licensed.Length < 12 || licensed.Any(renderer => renderer.sharedMaterials.Any(material =>
            material == null || material.shader == null || material.shader.name == "Hidden/InternalErrorShader")))
            throw new InvalidOperationException("Confira as malhas e os materiais dos modelos importados.");
        if (transforms.Count(item => item.GetComponent<MFWallReach>() != null) != 2)
            throw new InvalidOperationException("Os dois braços do Necrotério devem estar presentes.");
        var audioSources = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<AudioSource>(true)).ToArray();
        if (File.Exists(Quarto13StoreProps.ParanormalClip) && !audioSources
                .Any(source => source.clip != null && source.clip.name == "Explore_Corridor_Loop" && source.loop))
            throw new InvalidOperationException("Trilha de exploração ausente da cena.");
        if (File.Exists(Quarto13StoreProps.CircusClip) && !scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ScareEvent>(true))
                .Any(scare => scare.musicAccent != null && scare.musicAccent.clip != null &&
                    (AssetDatabase.GetAssetPath(scare.musicAccent.clip) == Slots + "Tensao.wav" ||
                     AssetDatabase.GetAssetPath(scare.musicAccent.clip) == Quarto13StoreProps.CircusClip) &&
                    scare.musicAccentSeconds > 0f))
            throw new InvalidOperationException("O clipe Circus Madness não está ligado ao jumpscare.");
        foreach (string decor in new[] { "ArmarioIndustrial", "CaixaEletrica", "EntulhoIndustrial", "CadeiraPediatria", "ArmarioPediatria", "ForroCaido",
            "PiaSanitario", "VasoSanitario", "BanheiraSanitario", "PrateleiraSanitario", "MacaNecro" })
            if (File.Exists(Slots + decor + ".prefab") &&
                !licensed.Any(renderer => renderer.sharedMaterials.Any(material => material != null && material.name == decor + "Acabamento")))
                throw new InvalidOperationException("Objeto decorativo ausente da cena: " + decor);
        Debug.Log($"Quarto 13: {licensed.Length} renderizadores com materiais dos pacotes na cena Cardboard.");
    }
}
