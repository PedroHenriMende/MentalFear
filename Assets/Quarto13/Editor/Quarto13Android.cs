using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

public sealed class Quarto13Android : IPreprocessBuildWithReport
{
    private const string AndroidFiles = "Assets/Plugins/Android";
    private const string Main = AndroidFiles + "/mainTemplate.gradle";
    private const string Properties = AndroidFiles + "/gradleTemplate.properties";
    private const string Package = "com.google.xr.cardboard";
    private const string LoaderType = "Google.XR.Cardboard.XRLoader";
    private static readonly string[] Dependencies =
    {
        "implementation 'androidx.appcompat:appcompat:1.6.1'",
        "implementation 'com.google.android.gms:play-services-vision:20.1.3'",
        "implementation 'com.google.android.material:material:1.12.0'",
        "implementation 'com.google.protobuf:protobuf-javalite:3.19.4'"
    };
    private static readonly string[] GradleProperties = { "android.enableJetifier=true", "android.useAndroidX=true" };

    public int callbackOrder => 0;

    [MenuItem("Quarto 13/Aplicar configurações Android")]
    public static void Configure()
    {
        PlayerSettings.productName = "MentalFear";
        PlayerSettings.companyName = "Projeto Quarto 13";
        PlayerSettings.bundleVersion = "1.5.0";
        PlayerSettings.Android.bundleVersionCode = 8;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "br.edu.projetorv.quarto13");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.Android.optimizedFramePacing = false;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
        EditorUserBuildSettings.buildAppBundle = false;

        var settings = Settings();
        Integer(settings, "activeInputHandler", 1);
        Boolean(settings, "useCustomMainGradleTemplate", true);
        Boolean(settings, "useCustomGradlePropertiesTemplate", true);
        settings.ApplyModifiedPropertiesWithoutUndo();
        ApplyGradleTemplates();
        EnableCardboard();
        AssetDatabase.SaveAssets();
        Debug.Log("QUARTO13_ANDROID_CONFIGURADO. Cardboard inicializa no Android.");
    }

    private static void EnableCardboard()
    {
        var target = BuildTargetGroup.Android;
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                out XRGeneralSettingsPerBuildTarget perTarget))
        {
            string path = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget")
                .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            perTarget = path != null ? AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path) : null;
            if (perTarget == null)
            {
                Directory.CreateDirectory("Assets/XR/Settings");
                AssetDatabase.Refresh();
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, "Assets/XR/Settings/XRGeneralSettingsPerBuildTarget.asset");
            }
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
        }
        if (!perTarget.HasManagerSettingsForBuildTarget(target))
            perTarget.CreateDefaultManagerSettingsForBuildTarget(target);
        var general = perTarget.SettingsForBuildTarget(target);
        var manager = general.AssignedSettings;
        if (!manager.activeLoaders.Any(loader => loader != null && loader.GetType().FullName == LoaderType) &&
            !XRPackageMetadataStore.AssignLoader(manager, LoaderType, target))
            throw new BuildFailedException("Não foi possível atribuir o loader do Cardboard ao Android.");
        general.InitManagerOnStart = true;
        EditorUtility.SetDirty(perTarget);
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(manager);
    }

    [MenuItem("Quarto 13/Gerar APK Cardboard")]
    public static void BuildApk() => BuildApk(Quarto13Scene.ScenePath);

    [MenuItem("Quarto 13/Asset Store/Gerar APK Cardboard")]
    [MenuItem("MF/Gerar APK Cardboard")]
    public static void BuildStoreApk() => BuildApk(Quarto13StoreProps.ScenePath);

    private static string sceneFromMenu;

    private static void BuildApk(string scenePath)
    {
        Validate(scenePath);
        Directory.CreateDirectory("Builds");
        BuildReport result;
        sceneFromMenu = scenePath;
        try
        {
            string output = scenePath == Quarto13StoreProps.ScenePath
                ? "Builds/MentalFear.apk" : "Builds/Quarto13_Legado.apk";
            result = BuildPipeline.BuildPlayer(new[] { scenePath }, output,
                BuildTarget.Android, BuildOptions.None);
        }
        finally
        {
            sceneFromMenu = null;
        }
        if (result.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException($"O Android build terminou com {result.summary.result}.");
        var apk = new FileInfo(result.summary.outputPath);
        Debug.Log($"QUARTO13_APK_PRONTO {apk.FullName} ({apk.Length} bytes)");
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform == BuildTarget.Android)
            Validate(sceneFromMenu ?? EditorBuildSettings.scenes.FirstOrDefault(scene => scene.enabled)?.path ??
                Quarto13StoreProps.ScenePath);
    }

    private static void ApplyGradleTemplates()
    {
        Directory.CreateDirectory(AndroidFiles);
        string installed = Path.Combine(EditorApplication.applicationContentsPath,
            "PlaybackEngines", "AndroidPlayer", "Tools", "GradleTemplates");
        EnsureTemplate(Main, installed);
        EnsureTemplate(Properties, installed);
        string contents = File.ReadAllText(Main);
        if (!contents.Contains("**DEPS**") || !contents.Contains("dependencies {"))
            throw new InvalidOperationException("Restaure o template gerado pelo Editor com o bloco dependencies e **DEPS**.");
        foreach (string dependency in Dependencies)
            if (!contents.Contains(dependency))
                contents = contents.Replace("**DEPS**", "    " + dependency + "\n**DEPS**");
        File.WriteAllText(Main, contents);

        var properties = File.ReadAllLines(Properties).ToList();
        foreach (string expected in GradleProperties)
        {
            string key = expected.Split('=')[0];
            properties.RemoveAll(line => line.TrimStart().StartsWith(key + "=", StringComparison.Ordinal));
            properties.Add(expected);
        }
        File.WriteAllLines(Properties, properties);
        AssetDatabase.Refresh();
    }

    private static void EnsureTemplate(string path, string installed)
    {
        if (File.Exists(path)) return;
        string source = Path.Combine(installed, Path.GetFileName(path));
        if (!File.Exists(source))
            throw new InvalidOperationException("Ative os templates em Player > Publishing Settings após instalar Android Build Support.");
        File.Copy(source, path);
    }

    private static void Validate(string scenePath)
    {
        if (!Application.unityVersion.StartsWith("6000.3.", StringComparison.Ordinal))
            throw new BuildFailedException("Para este projeto e entrega, use Unity 6.3 LTS (6000.3.x) pelo Unity Hub.");
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new BuildFailedException("Ative Android em File > Build Profiles.");
        if (!File.Exists(scenePath))
            throw new BuildFailedException("Gere a cena Cardboard correspondente antes de montar o APK.");
        if (scenePath == Quarto13Scene.ScenePath &&
            (!EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == scenePath) ||
             EditorBuildSettings.scenes.Count(scene => scene.enabled) != 1))
            throw new BuildFailedException("Gere a cena com HelloCardboard e deixe apenas Quarto13.unity na lista global.");
        if (!UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages()
                .Any(p => p.name == Package && p.version == "1.36.0"))
            throw new BuildFailedException("Resolva Google Cardboard XR Plugin 1.36.0 no Package Manager.");
        if (!CardboardStarts())
            throw new BuildFailedException("Marque Cardboard XR Plugin e Initialize XR on Startup na aba Android do XR Plug-in Management.");
        if (!File.Exists(Main) || !File.ReadAllText(Main).Contains("**DEPS**") ||
            Dependencies.Any(dependency => !File.ReadAllText(Main).Contains(dependency)) ||
            !File.Exists(Properties) || GradleProperties.Any(property => !File.ReadAllLines(Properties).Contains(property)))
            throw new BuildFailedException("Execute Quarto 13 > Aplicar configurações Android e confira os templates.");
    }

    private static bool CardboardStarts()
    {
        var general = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        return general != null && general.InitManagerOnStart && general.AssignedSettings != null &&
            general.AssignedSettings.activeLoaders.Any(loader => loader != null && loader.GetType().FullName == LoaderType);
    }

    private static SerializedObject Settings()
        => new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);

    private static void Integer(SerializedObject settings, string field, int value)
    {
        var prop = settings.FindProperty(field);
        if (prop != null) prop.intValue = value;
    }

    private static void Boolean(SerializedObject settings, string field, bool value)
    {
        var prop = settings.FindProperty(field);
        if (prop != null) prop.boolValue = value;
    }
}
