using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public sealed partial class Quarto13Scene
{
    private const string Freeprops = Quarto13StoreProps.Root + "/Freeprops/";
    private const string Nathan = "nathan-animated-003-walking-3d-man";
    private const string Carla = "carla-rigged-001-rigged-3d-business-women";

    private Transform MountFreeprop(string pack, Transform parent, Vector3 center, Vector3 size,
        string color, string normal = null, string modelName = "model.fbx", bool uniform = false)
    {
        if (storeProps == null) return null;
        string folder = Freeprops + pack + "/";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + modelName);
        if (model == null) return null;
        var result = Quarto13StoreProps.Mount(model, parent, center, size, uniform);
        result.name = pack;
        foreach (var renderer in result.GetComponentsInChildren<Renderer>())
        {
            var materials = renderer.sharedMaterials;
            for (int index = 0; index < materials.Length; index++)
            {
                string section = materials[index] != null ? materials[index].name : "Body";
                string colorKey = color.Replace("{material}", section);
                string normalKey = normal?.Replace("{material}", section);
                string materialName = "MF " + pack + " " + (color.Contains("{material}") ? section : "URP");
                var material = Mat(materialName, "#FFFFFF");
                string texture = FreepropTexture(folder, colorKey);
                string normalPath = FreepropTexture(folder, normalKey);
                if (texture != null) material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
                else material.color = Hex("#A6A99D");
                if (normalPath != null) ApplyNormal(material, normalPath);
                if (pack == "vintage-wheelchair")
                {
                    string metal = FreepropTexture(folder, "MetallicSmoothness");
                    if (metal != null)
                    {
                        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(metal));
                        material.EnableKeyword("_METALLICSPECGLOSSMAP");
                        material.SetFloat("_Smoothness", .55f);
                    }
                }
                EditorUtility.SetDirty(material);
                materials[index] = material;
            }
            renderer.sharedMaterials = materials;
        }
        return result;
    }

    private static string FreepropTexture(string folder, string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        return Directory.GetFiles(folder)
            .Where(path => Path.GetExtension(path) is ".png" or ".jpg" or ".jpeg")
            .FirstOrDefault(path => Path.GetFileName(path).Contains(key, StringComparison.OrdinalIgnoreCase))
            ?.Replace('\\', '/');
    }

    private bool MountNathan(string name, Transform parent, Vector3 start, Vector3 destination)
    {
        if (storeProps == null) return false;
        string path = Freeprops + Nathan + "/model.fbx";
        if (AssetImporter.GetAtPath(path) is not ModelImporter importer) return false;
        if (importer.animationType != ModelImporterAnimationType.Generic || !importer.importAnimation)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.SaveAndReimport();
        }
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(item => !item.name.StartsWith("__", StringComparison.Ordinal));
        if (clip == null) return false;
        var actor = Node(name, parent, start);
        var model = MountFreeprop(Nathan, actor, Vector3.up * .87f, Vector3.one * 1.74f, "_dif", uniform: true);
        model.localRotation = Quaternion.Euler(0f, 180f, 0f);
        string controller = Freeprops + Nathan + "/Caminhada.controller";
        var animation = AssetDatabase.LoadAssetAtPath<AnimatorController>(controller);
        if (animation == null)
        {
            var loop = UnityEngine.Object.Instantiate(clip);
            loop.name = "Caminhada em ciclo";
            var settings = AnimationUtility.GetAnimationClipSettings(loop);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(loop, settings);
            AssetDatabase.CreateAsset(loop, Freeprops + Nathan + "/Caminhada.anim");
            animation = AnimatorController.CreateAnimatorControllerAtPathWithClip(controller, loop);
        }
        var animator = model.GetComponentInChildren<Animator>();
        if (animator == null) animator = model.GetChild(0).gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = animation;
        animator.applyRootMotion = false;
        var patrol = actor.gameObject.AddComponent<MFPatrol>();
        patrol.destination = destination;
        return true;
    }

    private bool MountTelevisionClown(Transform parent)
    {
        const string pack = "murder-the-clown-jumpscare";
        const string file = "murder_the_clown_jumpscare.fbx";
        string path = Freeprops + pack + "/" + file;
        var model = MountFreeprop(pack, parent, Vector3.up * .80f, Vector3.one * 1.60f,
            "Clown_DFS", modelName: file, uniform: true);
        if (model == null) return false;

        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(item => !item.name.StartsWith("__", StringComparison.Ordinal));
        if (clip == null) return true;

        string controllerPath = Freeprops + pack + "/SustoTV.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)
            ?? AnimatorController.CreateAnimatorControllerAtPathWithClip(controllerPath, clip);
        var animator = model.GetComponentInChildren<Animator>();
        if (animator == null) animator = model.GetChild(0).gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        return true;
    }

    private void DanceConsultation(Transform room, ScareEvent scare)
    {
        const string pack = "horror-girl";
        string path = Freeprops + pack + "/model.fbx";
        var actor = Node("Horror Girl — dança", room, new Vector3(0f, .02f, 2.52f));
        var model = MountFreeprop(pack, actor, Vector3.up * .84f, Vector3.one * 1.68f,
            "{material}_diffuse", "{material}_normal", uniform: true);
        if (model == null) return;
        var bones = model.GetComponentsInChildren<Transform>();
        var foot = bones.FirstOrDefault(bone => bone.name == "LeftFoot");
        var toe = bones.FirstOrDefault(bone => bone.name == "LeftToeBase");
        if (foot != null && toe != null)
        {
            Vector3 forward = Vector3.ProjectOnPlane(actor.InverseTransformVector(toe.position - foot.position), Vector3.up);
            if (forward.sqrMagnitude > .00001f)
            {
                var yaw = Quaternion.Euler(0f, Vector3.SignedAngle(forward, Vector3.back, Vector3.up), 0f);
                model.SetLocalPositionAndRotation(Vector3.up * .84f + yaw * (model.localPosition - Vector3.up * .84f), yaw);
            }
        }
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        foreach (var material in renderer.sharedMaterials)
        {
            if (material == null || !(material.name.EndsWith("material0000", StringComparison.Ordinal) ||
                material.name.EndsWith("material0008", StringComparison.Ordinal))) continue;
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", .35f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(material);
        }
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .Where(item => !item.name.StartsWith("__", StringComparison.Ordinal))
            .OrderByDescending(item => item.length).FirstOrDefault();
        if (clip == null) throw new InvalidOperationException("A animação da Horror Girl não foi importada.");
        string controllerPath = Freeprops + pack + "/Danca.controller";
        var animator = model.GetComponentInChildren<Animator>();
        if (animator == null) animator = model.GetChild(0).gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)
            ?? AnimatorController.CreateAnimatorControllerAtPathWithClip(controllerPath, clip);
        animator.applyRootMotion = false;

        Lamp("Luz quente do consultório", room, new Vector3(0, 2.4f, 1.12f), Hex("#FFE0AE"), 2.25f, 4.5f);
        scare.source.transform.localPosition = new Vector3(0, 1.08f, 1.73f);
        scare.source.volume = .48f;
        scare.source.maxDistance = 9f;
        scare.sound = audio["danca_consultorio"];
        scare.activate = Only(actor);
        scare.holdSeconds = Mathf.Max(scare.sound.length, clip.length);
        actor.gameObject.SetActive(false);
    }
}
