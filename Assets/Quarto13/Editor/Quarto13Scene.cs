using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public sealed partial class Quarto13Scene
{
    public const string Root = "Assets/Quarto13";
    public const string Generated = Root + "/Generated";
    public const string ScenePath = Root + "/Scenes/Quarto13.unity";

    private readonly string[] rooms =
        { "Rouparia", "Consultório", "Pediatria", "Enfermaria", "Raio-X", "Necrotério" };
    private readonly float[] stations = { 8f, 13f, 18f, 23f, 28f, 33f, 40f };
    private readonly string[] hints =
    {
        "01  ROUPARIA ←\nElevador interditado. Siga as setas.",
        "02  CONSULTÓRIO →\nPlantão noturno. Sem atendimento.",
        "03  PEDIATRIA ←\nA festa já devia ter acabado.",
        "04  ENFERMARIA →\nNão acorde os pacientes.",
        "05  RAIO-X ←\nO aparelho foi desligado.",
        "06  NECROTÉRIO →\nVocê também ouviu isso?",
        "13  QUARTO 13\nO som vem de dentro."
    };
    private readonly float[] eventHold = { 3f, 2.5f, 3f, 3.5f, 3f, 3.5f };
    private readonly string[] notes =
    {
        "FICHA 013\nCasaco azul. Bolso direito costurado à mão.",
        "PLANTÃO 01:13\nTerceira noite sem resposta.",
        "REGISTRO DE VISITAS\nHelena trouxe balas de hortelã. De novo.",
        "ENFERMARIA\nEla chamou pelo neto de novo.",
        "REGISTRO DE IMAGEM\nPaciente 013. Mesmo rosto.",
        "SEM REMOÇÃO PROGRAMADA\nO coração ainda bate. Siga o som."
    };
    private readonly DoorInteractable[] doors = new DoorInteractable[7];
    private readonly GameObject[] arrows = new GameObject[7];
    private readonly Dictionary<string, AudioClip> audio = new Dictionary<string, AudioClip>();
    private readonly bool preview;
    private readonly bool blueDoorPilot;
    private readonly Quarto13StoreProps storeProps;
    private Scene scene;
    private GameObject samplePlayer;
    private int interactive;
    private Material wall, trim, floor, ivory, glass, dark, rubber, amber, mint, paper, oxide;
    private TMP_FontAsset font;
    private Light hallA, hallB, bedsideLight;
    private AudioSource heart, corridorAmbience, grandmother;
    private Transform bedside;
    private TMP_Text caption;
    private ScreenFader fader;

    private Quarto13Scene(bool preview, bool withStoreProps = false, bool blueDoorPilot = false)
    {
        this.preview = preview;
        this.blueDoorPilot = blueDoorPilot;
        if (withStoreProps) storeProps = new Quarto13StoreProps();
    }

    [MenuItem("Quarto 13/Gerar cena com HelloCardboard")]
    public static void Generate()
    {
        if (!Application.unityVersion.StartsWith("6000.3.", StringComparison.Ordinal))
            Debug.LogWarning("A entrega usa Unity 6.3 LTS (6000.3.x).");
        new Quarto13Scene(false).Build();
    }

    [MenuItem("Quarto 13/Gerar prévia monoscópica no Editor")]
    public static void GeneratePreview() => new Quarto13Scene(true).Build();

    [MenuItem("Quarto 13/Asset Store/Gerar cena Cardboard")]
    public static void GenerateStore() => new Quarto13Scene(false, true).Build();

    [MenuItem("Quarto 13/Asset Store/Gerar prévia no Editor")]
    public static void GenerateStorePreview() => new Quarto13Scene(true, true).Build();

    [MenuItem("MF/Abrir prévia atual")]
    public static void OpenCurrentPreview()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Quarto13StoreProps.PreviewPath) == null)
            GenerateStorePreview();
        else
            EditorSceneManager.OpenScene(Quarto13StoreProps.PreviewPath);
    }

    [MenuItem("MF/Gerar prévia da porta azul")]
    public static void GenerateBlueDoorPilot()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            new Quarto13Scene(true, blueDoorPilot: true).Build();
    }

    private void Build()
    {
        string sample = preview ? null : FindCardboardSample();
        if (!preview && string.IsNullOrEmpty(sample))
            throw new InvalidOperationException("Importe Samples > Hello Cardboard no Cardboard 1.36.0.");

        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (font == null)
            throw new InvalidOperationException("Importe Window > TextMeshPro > Import TMP Essential Resources.");

        Directory.CreateDirectory(Generated);
        Directory.CreateDirectory(Root + "/Scenes");
        AssetDatabase.Refresh();
        ConfigurePipeline();
        interactive = EnsureInteractiveLayer();
        Quarto13Audio.CreateClips(Generated, audio);

        Scene source = default;
        if (!preview)
        {
            source = EditorSceneManager.OpenScene(sample);
            samplePlayer = source.GetRootGameObjects().FirstOrDefault(item => item.name == "Player");
            if (samplePlayer == null) throw new InvalidOperationException("Player ausente no HelloCardboard.");
        }

        scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
            preview ? NewSceneMode.Single : NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        if (source.IsValid())
        {
            var copy = UnityEngine.Object.Instantiate(samplePlayer);
            copy.name = "Player";
            if (copy.scene != scene) SceneManager.MoveGameObjectToScene(copy, scene);
            samplePlayer = copy;
            EditorSceneManager.CloseScene(source, true);
        }

        MakeMaterials();
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.067f;
        RenderSettings.fogColor = Hex("#121B20");
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Hex("#526167");

        var root = Node("Hospital São Gabriel de Sertãozinho", null, Vector3.zero);
        var lobby = Node("Recepção", root, new Vector3(0, 0, -17));
        var corridor = Node("Corredor", root, Vector3.zero);
        var markers = Node("Destinos", root, Vector3.zero);
        var guides = Node("Setas", corridor, Vector3.zero);
        var receiving = MakeReception(lobby);
        MakeHall(corridor);
        if (storeProps?.HasBathroom == true) MakeBathroom(corridor);
        for (int i = 0; i < rooms.Length; i++)
            MakeRoom(corridor, i);
        MakeLockedDoor(corridor);
        MakeFinalRoom(corridor, markers);
        ArchitecturalDetails(lobby, corridor);
        MountNathan("Nathan em ronda", lobby, new Vector3(.15f, 0f, 6.31f), new Vector3(2.55f, 0f, 4.23f));
        MountNathan("Nathan no corredor", corridor, new Vector3(.90f, 0f, 10.85f), new Vector3(.90f, 0f, 4.85f));
        DressCorridorWalls(corridor);

        for (int i = 0; i < stations.Length; i++)
        {
            var destination = Node($"Destino {i + 1:00}", markers, new Vector3(0, 1.6f, stations[i]));
            float start = i == 0 ? 2f : stations[i - 1];
            arrows[i] = MakeArrow(guides, new Vector3(0, 0.38f, start + 3.4f), i, destination);
            if (i > 0) doors[i - 1].nextArrow = arrows[i];
            arrows[i].SetActive(i == 0);
        }

        var corridorStart = Node("Início corredor", markers, new Vector3(0, 1.6f, 2));
        var player = MakePlayer(out var interactor);
        var ambience = Audio(Node("Áudio corredor", root, Vector3.zero), "ambiente", 0.30f, true);
        if (storeProps?.CorridorMusic != null)
        {
            ambience.clip = storeProps.CorridorMusic;
            ambience.volume = .24f;
        }
        corridorAmbience = ambience;
        var ending = Node("Final", root, Vector3.zero).gameObject.AddComponent<EndingSequence>();
        ending.fader = fader;
        ending.monitor = heart;
        ending.voice = grandmother;
        ending.ambience = ambience;
        ending.bedside = bedside;
        ending.bedsideLight = bedsideLight;

        interactor.ending = ending;
        interactor.bell = receiving;
        interactor.narration = Audio(interactor.transform, null, .8f);
        interactor.arrivalNarration = audio["protagonista_chegada"];
        interactor.corridorNarration = audio["protagonista_corredor"];
        ending.finalNarration = audio["protagonista_final_revelacao"];
        interactor.player = player;
        interactor.message = caption;
        interactor.interactive = 1 << interactive;
        receiving.corridor = corridor.gameObject;
        receiving.corridorStart = corridorStart;
        receiving.corridorAmbience = corridorAmbience;
        receiving.fader = fader;
        var flashlight = Lamp("Lanterna do jogador", interactor.transform,
            new Vector3(.065f, -.065f, .08f), Hex("#F1E5CD"), 4.0f, 12f);
        flashlight.type = LightType.Spot;
        flashlight.spotAngle = 56f;
        flashlight.innerSpotAngle = 26f;
        flashlight.cookie = storeProps?.FlashlightCookie;
        flashlight.enabled = false;
        receiving.corridorFlashlight = flashlight;
        corridor.gameObject.SetActive(false);

        string savePath = blueDoorPilot ? Root + "/Scenes/MF_PortaAzul_Piloto.unity" : storeProps == null
            ? (preview ? Root + "/Scenes/Quarto13Preview.unity" : ScenePath)
            : (preview ? Quarto13StoreProps.PreviewPath : Quarto13StoreProps.ScenePath);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, savePath))
            throw new InvalidOperationException("Não foi possível salvar " + savePath);
        if (!preview)
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(savePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("QUARTO13_CENA_PRONTA " + savePath);
    }

    private Transform MakePlayer(out VRGazeInteractor interactor)
    {
        Transform player;
        Camera camera;
        if (preview)
        {
            player = Node("Player — prévia", null, Vector3.zero);
            camera = Node("Main Camera", player, Vector3.zero).gameObject.AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();
            camera.gameObject.AddComponent<MFPreviewMouseLook>();
            var dot = Ball("Retículo de prévia", camera.transform, new Vector3(0, 0, 1.45f),
                Vector3.one * 0.014f, mint);
            dot.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        else
        {
            player = samplePlayer.transform;
            camera = samplePlayer.GetComponentInChildren<Camera>(true);
            if (camera == null) throw new InvalidOperationException("Câmera ausente no Player da amostra.");
            var reticle = player.GetComponentsInChildren<MonoBehaviour>(true)
                .FirstOrDefault(behaviour => behaviour != null &&
                    behaviour.GetType().Name == "CardboardReticlePointer");
            if (reticle == null) throw new InvalidOperationException("Retículo ausente no Player da amostra.");
            var pose = player.GetComponentsInChildren<MonoBehaviour>(true)
                .FirstOrDefault(behaviour => behaviour != null &&
                    behaviour.GetType().Name == "TrackedPoseDriver");
            if (pose == null) throw new InvalidOperationException("Tracked Pose Driver ausente na amostra.");

            // O Cardboard é 3DoF. A posição local da câmera fica na origem do Player.
            var trackedPose = new SerializedObject(pose);
            var trackingType = trackedPose.FindProperty("m_TrackingType");
            if (trackingType != null && trackingType.propertyType == SerializedPropertyType.Enum)
            {
                int rotationOnly = Array.IndexOf(trackingType.enumNames, "RotationOnly");
                if (rotationOnly >= 0)
                    trackingType.enumValueIndex = rotationOnly;
            }
            var updateType = trackedPose.FindProperty("m_UpdateType");
            if (updateType != null && updateType.propertyType == SerializedPropertyType.Enum)
            {
                int latestPose = Array.IndexOf(updateType.enumNames, "UpdateAndBeforeRender");
                if (latestPose >= 0)
                    updateType.enumValueIndex = latestPose;
            }
            trackedPose.ApplyModifiedPropertiesWithoutUndo();

            var data = new SerializedObject(reticle);
            var field = data.GetIterator();
            bool set = false;
            while (field.Next(true))
            {
                if (field.propertyType != SerializedPropertyType.LayerMask) continue;
                field.intValue = 1 << interactive;
                set = true;
            }
            if (!set) throw new InvalidOperationException("Máscara do retículo não encontrada.");
            data.ApplyModifiedPropertiesWithoutUndo();
            // Exclui o controlador da demonstração se vier anexado ao Player.
            foreach (var behaviour in player.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour != null && behaviour.GetType().Name is "XRPlugin" or "ObjectController")
                    UnityEngine.Object.DestroyImmediate(behaviour);
        }

        player.SetPositionAndRotation(new Vector3(0, 1.6f, -15f), Quaternion.identity);
        camera.name = "Main Camera";
        camera.tag = "MainCamera";
        camera.transform.localPosition = Vector3.zero;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Hex("#121B20");
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 95f;
        camera.fieldOfView = 64f;
        if (preview) camera.transform.localRotation = Quaternion.Euler(11f, 0, 0);
        interactor = camera.gameObject.AddComponent<VRGazeInteractor>();

        var fade = GameObject.CreatePrimitive(PrimitiveType.Quad);
        fade.name = "Fade quad";
        fade.transform.SetParent(camera.transform, false);
        fade.transform.localPosition = Vector3.forward * 0.30f;
        fade.transform.localScale = new Vector3(2.4f, 2.4f, 1);
        UnityEngine.Object.DestroyImmediate(fade.GetComponent<Collider>());
        var fadeRenderer = fade.GetComponent<MeshRenderer>();
        fadeRenderer.sharedMaterial = FadeMaterial();
        fadeRenderer.shadowCastingMode = ShadowCastingMode.Off;
        fadeRenderer.enabled = false;
        fader = fade.AddComponent<ScreenFader>();
        fader.quad = fadeRenderer;
        MessagePanel(camera, interactor);
        return player;
    }

    private static string FindCardboardSample()
    {
        var sample = UnityEditor.PackageManager.UI.Sample
            .FindByPackage("com.google.xr.cardboard", "1.36.0")
            .FirstOrDefault(item => item.displayName == "Hello Cardboard");
        if (!string.IsNullOrEmpty(sample.displayName) && !sample.isImported)
            sample.Import();
        return AssetDatabase.FindAssets("HelloCardboard t:Scene")
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(path => path.StartsWith("Assets/", StringComparison.Ordinal) &&
                path.Contains("/Hello Cardboard/"));
    }

    private IntroSequence MakeReception(Transform lobby)
    {
        Shell("Recepção", lobby, 8, 3.2f, 10, 5);
        var counter = Node("Balcão em L", lobby, new Vector3(-1.40f, 0, 5.67f));
        var walnut = Mat("Recepção • madeira escura", "#4E4038");
        var stone = Mat("Recepção • pedra do balcão", "#ABA79B");
        Box("Corpo frontal", counter, new Vector3(0, .51f, 0), new Vector3(3.34f, 1.02f, .70f), walnut);
        Box("Capota de pedra", counter, new Vector3(0, 1.04f, 0), new Vector3(3.47f, .10f, .82f), stone);
        Box("Retorno lateral", counter, new Vector3(-1.30f, .51f, 1.08f), new Vector3(.72f, 1.02f, 1.52f), walnut);
        Box("Tampo lateral", counter, new Vector3(-1.30f, 1.04f, 1.08f), new Vector3(.80f, .10f, 1.54f), stone);
        Box("Rodapé recuado", counter, new Vector3(0, .075f, -.27f), new Vector3(3.28f, .15f, .14f), dark);
        Box("Painel frontal", counter, new Vector3(0, .58f, -.357f), new Vector3(3.07f, .72f, .028f), Mat("Recepção • painel verde", "#2C4845"));
        for (int i = -5; i <= 5; i++)
            Box("Junta de madeira", counter, new Vector3(i * .254f, .58f, -.374f), new Vector3(.020f, .70f, .018f), walnut);
        Box("Friso sob o tampo", counter, new Vector3(0, .96f, -.372f), new Vector3(3.08f, .018f, .030f), amber);

        var bell = Node("Campainha", lobby, new Vector3(-.78f, 1.19f, 5.45f));
        var brass = Mat("Recepção • latão da campainha", "#B89051");
        brass.SetFloat("_Metallic", .58f);
        brass.SetFloat("_Smoothness", .44f);
        Ball("Base de borracha", bell, new Vector3(0,-.076f,0), new Vector3(.30f,.038f,.30f), rubber);
        Ball("Cúpula de latão", bell, Vector3.zero, new Vector3(.275f,.14f,.275f), brass);
        Ball("Botão", bell, Vector3.up * .085f, new Vector3(.065f,.038f,.065f), brass);
        Target(bell, new Vector3(.75f, .47f, .62f));
        Sign(counter, new Vector3(.62f, .87f, -.385f), "TOQUE PARA\nSER ATENDIDO", .72f, .21f, .16f);
        storeProps?.MountMedicalBox(lobby, new Vector3(-2.61f, 1.23f, 6.52f));
        var intro = bell.gameObject.AddComponent<IntroSequence>();
        intro.reception = lobby.gameObject;
        intro.voicemail = Audio(Node("Celular — mensagem salva de Helena", lobby, new Vector3(0,1.4f,3)), "recado", .66f);
        intro.bellSound = Audio(bell, "campainha", 0.56f, spatial: 1f);
        intro.ringing = Audio(bell, "zumbido", 0.32f);
        intro.openingScream = Audio(Node("Grito vindo da ala", lobby, new Vector3(1.05f, 1.45f, 8.8f)),
            null, .53f, spatial: .78f);
        intro.openingScream.clip = audio["grito_inicio"] ?? audio["grito"];
        intro.lobbyMusic = Audio(lobby, "recepcao", 0.24f, true);
        intro.lobbyMusic.playOnAwake = true;
        var lamp1 = Lamp("Luz balcão", lobby, new Vector3(-.88f, 2.68f, 5.34f), Hex("#FFE0AC"), 5.1f, 7f);
        var lamp2 = Lamp("Luz sala de espera", lobby, new Vector3(2.02f, 2.79f, 7.0f), Hex("#ABD7DC"), 3.1f, 8.4f);
        intro.receptionLights = Flicker(lobby, 2, 0.5f, lamp1, lamp2);
        return intro;
    }

    private void MakeHall(Transform corridor)
    {
        Box("Piso", corridor, new Vector3(0, -0.10f, 21), new Vector3(3.72f, 0.2f, 42), floor);
        SurfacePanel("Piso modular de granilite", corridor, new Vector3(0,.006f,21),
            new Vector2(3.43f,42), Quaternion.Euler(90,0,0), Surface.Terrazzo);
        Box("Teto", corridor, new Vector3(0, 3.05f, 21), new Vector3(3.72f, 0.1f, 42), dark);
        Box("Parede inicial", corridor, new Vector3(0, 1.5f, 0), new Vector3(3.72f, 3f, .2f), wall);
        BuildWall(corridor, -1, storeProps?.HasBathroom == true
            ? new[] { 8f, 18f, 28f, 35.7f } : new[] { 8f, 18f, 28f });
        BuildWall(corridor, 1, new[] { 10.25f, 13f, 23f, 33f });
        for (int side = -1; side <= 1; side += 2)
            Box("Faixa guia", corridor, new Vector3(side * 1.37f, .012f, 21), new Vector3(.045f,.016f,41.6f), trim);
        hallA = Lamp("Luz frente", corridor, new Vector3(0, 2.8f, 9), Hex("#A4DCCD"), 2.45f, 16f);
        hallB = Lamp("Luz fundo", corridor, new Vector3(0, 2.8f, 30), Hex("#74ADC0"), 1.95f, 18f);
    }

    private void MakeBathroom(Transform corridor)
    {
        var room = Node("Sanitário interditado", corridor, new Vector3(-1.8f, 0, 35.7f));
        room.localRotation = Quaternion.Euler(0, -90, 0);
        Shell("Sanitário", room, 4, 3, 4, 2f, true);
        Sign(room, new Vector3(0, 2.52f, -.13f), "SANITÁRIO  •  INTERDITADO", 1.64f, .26f, .25f);
        Sign(room, new Vector3(-.24f, 1.52f, 3.86f), "COMPANHANTES\nAguarde no corredor", 1.37f, .36f, .21f);
        Box("Espelho envelhecido", room, new Vector3(-1.18f, 1.62f, 3.84f),
            new Vector3(.62f, .68f, .045f), glass);
        Box("Ralo", room, new Vector3(.18f,.023f,1.68f), new Vector3(.21f,.022f,.21f), rubber);
        storeProps.DecorateBathroom(room);
    }

    private void BuildWall(Transform corridor, int side, float[] gaps)
    {
        const float halfWidth = .69f;
        float previous = 0;
        foreach (float z in gaps)
        {
            WallSection(corridor, side, previous, z - halfWidth);
            Box("Verga da porta", corridor, new Vector3(side * 1.80f, 2.625f, z),
                new Vector3(.16f,.75f,2f * halfWidth), wall);
            previous = z + halfWidth;
        }
        WallSection(corridor, side, previous, 42f);
    }

    private void WallSection(Transform corridor, int side, float from, float to)
    {
        float length = to - from;
        float z = (from + to) / 2;
        Box("Parede", corridor, new Vector3(side * 1.80f, 1.50f, z), new Vector3(.16f,3f,length), wall);
        var facing = Quaternion.Euler(0, side * 90, 0);
        SurfacePanel("Reboco do corredor", corridor, new Vector3(side * 1.715f,1.99f,z),
            new Vector2(length,2.02f), facing, Surface.Reboco);
        SurfacePanel("Azulejos clínicos", corridor, new Vector3(side * 1.702f,.497f,z),
            new Vector2(length,.995f), facing, Surface.Azulejo);
        Box("Corrimão", corridor, new Vector3(side * 1.675f, .98f, z), new Vector3(.085f,.055f,length), ivory);
        Box("Rodapé", corridor, new Vector3(side * 1.67f, .07f, z), new Vector3(.065f,.14f,length), rubber);
    }

    private void MakeRoom(Transform corridor, int i)
    {
        int side = i % 2 == 0 ? -1 : 1;
        var room = Node($"{i + 1:00} {rooms[i]}", corridor, new Vector3(side * 1.80f, 0, stations[i]));
        room.localRotation = Quaternion.Euler(0, side * 90f, 0);
        Shell(rooms[i], room, 4, 3, 4, 2f, true);
        doors[i] = MakeDoor(room, $"{i + 1:00}  {rooms[i].ToUpperInvariant()}", (blueDoorPilot || storeProps != null) && i == 0);
        var scareNode = Node("Evento", room, Vector3.zero);
        var scare = scareNode.gameObject.AddComponent<ScareEvent>();
        scare.source = Audio(Node("Áudio 3D", room, new Vector3(.05f, 1.45f, 1.00f)), null, .61f, spatial: 1f);
        scare.holdSeconds = eventHold[i];
        doors[i].scare = scare;
        switch (i)
        {
            case 0: CreepyGirl(room, scare); break;
            case 1: DanceConsultation(room, scare); break;
            case 2: Clown(room, scare); break;
            case 3: Ward(room, scare); break;
            case 4: Television(room, scare); break;
            case 5: Morgue(room, scare); break;
        }
        var note = Node("Registro do plantão", room, new Vector3(0f, i == 5 ? 2.07f : 1.95f, .50f));
        Sign(note, Vector3.zero, notes[i], 1.15f, .33f, .22f);
        note.gameObject.SetActive(false);
        scare.reveal = note.gameObject;
        scare.revealAfterSeconds = i == 5 ? 4.25f : i == 3 ? 3f : 2f;
    }

    private void CreepyGirl(Transform room, ScareEvent scare)
    {
        var girl = Node("Aparição da Creepy Teen Girl", room, new Vector3(0, .02f, 2.66f));
        var pose = Node("Pose da garota", girl, Vector3.zero);
        pose.localRotation = Quaternion.Euler(0, 180f, 0);
        var model = MountFreeprop("creepy-teen-girl", pose, new Vector3(0, .81f, 0),
            Vector3.one * 1.62f, "embedded_0", uniform: true);
        if (model != null)
        {
            Lamp("Luz da aparição", girl, new Vector3(0, 1.73f, -.58f), Hex("#B4D5CA"), 1.32f, 2.8f);
            scare.activate = Only(girl);
            scare.hideAfterMotion = Only(girl);
            scare.movingObject = girl;
            scare.localMotionOffset = new Vector3(0, 0, -1.13f);
            scare.moveSeconds = .40f;
            scare.pauseAtEndOfMotion = .76f;
        }
        girl.gameObject.SetActive(false);

        var coat = Node("Casaco azul de Helena", room, new Vector3(.28f, .08f, .98f));
        Box("Casaco dobrado", coat, Vector3.zero, new Vector3(.39f, .085f, .31f), Mat("Casaco de Helena", "#476581"));
        Sign(coat, new Vector3(0, .11f, -.18f), "HELENA", .24f, .09f, .10f);
        coat.gameObject.SetActive(false);
        scare.showAfterMotion = Only(coat);
        scare.delay = 1.15f;
        scare.flicker = Flicker(room, 1, .28f, hallA);
        scare.sound = audio["batidas"];
        scare.followUpSound = audio["gaveta"];
    }

    private void Clown(Transform room, ScareEvent scare)
    {
        storeProps?.DecoratePediatrics(room);
        var clown = Node("Palhaço", room, new Vector3(0, .03f, 2.45f));
        var model = storeProps?.MountClown(clown);
        if (model == null) MakeClownFigure(clown);
        else model.localRotation = Quaternion.Euler(0, 90, 0);
        if (storeProps?.ChaseMusic != null)
        {
            scare.musicAccent = Audio(Node("Trilha do susto", room, new Vector3(0, 1.3f, 1.25f)),
                null, .26f, spatial: .25f);
            scare.musicAccent.clip = storeProps.ChaseMusic;
        }
        ConfigureClownScare(room, scare, clown);
    }

    private void MakeClownFigure(Transform clown)
    {
        Ball("Macacão", clown, new Vector3(0,.75f,0), new Vector3(.61f,.89f,.44f), trim);
        Ball("Cabeça", clown, new Vector3(0,1.42f,0), new Vector3(.50f,.54f,.43f), ivory);
        Ball("Nariz", clown, new Vector3(0,1.42f,-.24f), Vector3.one * .13f, oxide);
        Box("Boca", clown, new Vector3(0,1.28f,-.192f), new Vector3(.21f,.042f,.055f), oxide);
        for (int side = -1; side <= 1; side += 2)
        {
            Ball("Cabelo", clown, new Vector3(side*.26f,1.50f,.02f), Vector3.one * .23f, oxide);
            Ball("Olho", clown, new Vector3(side*.09f,1.51f,-.19f), Vector3.one * .06f, dark);
            Ball("Bota", clown, new Vector3(side*.17f,.12f,-.07f), new Vector3(.26f,.20f,.38f), oxide);
        }
        Stick("Corneta", clown, new Vector3(.20f,1.16f,-.07f), new Vector3(.27f,1.18f,-.52f), .13f, amber);
        Ball("Bocal", clown, new Vector3(.27f,1.18f,-.54f), new Vector3(.24f,.24f,.08f), amber);
    }

    private void ConfigureClownScare(Transform room, ScareEvent scare, Transform clown)
    {
        Light lamp = Lamp("Luz surpresa", room, new Vector3(0,2.5f,1.45f), Hex("#FFD7A0"), 8, 5);
        lamp.gameObject.SetActive(false);
        clown.gameObject.SetActive(false);
        scare.activate = new[] { clown.gameObject, lamp.gameObject };
        scare.hideAtEnd = Only(lamp.transform);
        scare.delay = .68f;
        scare.movingObject = clown;
        scare.localMotionOffset = new Vector3(0, -.55f, -2.05f);
        scare.moveSeconds = .17f;
        scare.pauseAtEndOfMotion = .56f;
        scare.returnSeconds = .48f;
        scare.sound = audio["grito"];
        scare.followUpSound = audio["corneta"];
        scare.playParticlesAfterMotion = true;
        var confetti = Node("Confete", room, new Vector3(.25f,1.25f,.85f)).gameObject.AddComponent<ParticleSystem>();
        var main = confetti.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1.3f;
        main.startLifetime = 1.3f;
        main.startSpeed = 1.35f;
        main.startSize = .07f;
        main.startColor = new ParticleSystem.MinMaxGradient(Hex("#FFC052"), Hex("#73E2D4"));
        main.gravityModifier = .48f;
        main.maxParticles = 60;
        confetti.transform.localRotation = Quaternion.Euler(-65f, 180f, 0);
        var emission = confetti.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 48) });
        confetti.GetComponent<ParticleSystemRenderer>().sharedMaterial = mint;
        scare.particles = confetti;
    }

    private void Ward(Transform room, ScareEvent scare)
    {
        MountFreeprop("hospital-stuff", room, new Vector3(1.37f, .89f, 3.44f),
            new Vector3(.86f, 1.78f, .29f), "");
        for (int side = -1; side <= 1; side += 2)
            Bed(room, new Vector3(side * .82f, 0, 2.52f));
        scare.flicker = Flicker(room, 1, 1.1f, hallB);
        scare.darkSwapDelay = .62f;
        scare.delay = 1.3f;
        var trolley = Node("Carrinho da ronda", room, new Vector3(.30f,0,2.5f));
        DrawerCart(trolley, Vector3.zero);
        scare.movingObject = trolley;
        scare.localMotionOffset = new Vector3(-.55f,0,-1.30f);
        scare.moveSeconds = .42f;
        scare.followUpSound = audio["batidas"];
        scare.sound = audio["tensao"];
    }

    private void Television(Transform room, ScareEvent scare)
    {
        Box("Mesa TV", room, new Vector3(0,.47f,1.37f), new Vector3(1.45f,.91f,.71f), trim);
        Vector3 screenCenter = new Vector3(0,1.31f,.925f);
        Vector3 screenSize = new Vector3(.94f,.58f,.025f);
        if (storeProps?.HasTelevision != true)
        {
            Box("Tubo", room, new Vector3(0,1.29f,1.29f), new Vector3(1.17f,.76f,.65f), dark);
            Box("Tela desligada", room, new Vector3(0,1.31f,.955f), new Vector3(.94f,.58f,.035f), glass);
        }
        else
        {
            Transform screen = storeProps.MountTelevision(room);
            if (screen != null)
            {
                screenCenter = room.InverseTransformPoint(screen.position);
                screenSize.x = screen.lossyScale.x;
                screenSize.y = screen.lossyScale.y;
            }
        }
        var staticScreen = Box("Estática depois do susto", room, screenCenter, screenSize, NoiseMaterial());
        staticScreen.gameObject.SetActive(false);
        scare.activate = Only(staticScreen);
        scare.sound = audio["estatica"];

        var creature = Node("Murder the Clown — salto da TV", room, screenCenter + new Vector3(0, -.72f, -.12f));
        bool hasClown = MountTelevisionClown(creature);
        creature.gameObject.SetActive(false);
        if (!hasClown) return;
        Lamp("Clarão da TV", creature, new Vector3(0, 1.93f, -.70f), Hex("#C8E9FF"), 4.1f, 3.6f);
        scare.switchOnAfterDark = Only(creature);
        scare.hideAfterMotion = Only(creature);
        scare.darkSwapDelay = .61f;
        scare.movingObject = creature;
        scare.localMotionOffset = new Vector3(0, -.44f, -1.55f);
        scare.viewerClearance = 1.05f;
        scare.movingObjectEyeHeight = 1.50f;
        scare.motionArcHeight = .24f;
        scare.moveSeconds = .23f;
        scare.pauseAtEndOfMotion = .55f;
        scare.motionSound = audio["grito"];
    }

    private void Morgue(Transform room, ScareEvent scare)
    {
        storeProps?.DecorateMorgue(room);
        for (int i = 0; i < 3; i++)
        {
            float y = .53f + i * .68f;
            Box("Frente fria", room, new Vector3(0,y,2.26f), new Vector3(2.15f,.62f,.35f), i == 1 ? dark : trim);
            if (i != 1)
                Box("Puxador", room, new Vector3(0,y,2.047f), new Vector3(.31f,.06f,.10f), ivory);
        }
        var tray = Node("Gaveta móvel", room, new Vector3(0, 1.17f, 2.10f));
        Box("Bandeja", tray, new Vector3(0,0,.64f), new Vector3(1.30f,.12f,1.37f), ivory);
        Box("Frente gaveta", tray, Vector3.zero, new Vector3(1.33f,.40f,.10f), trim);
        scare.movingObject = tray;
        scare.endPoint = Node("Gaveta aberta", room, new Vector3(0,1.17f,.83f));
        scare.moveSeconds = .85f;
        scare.sound = audio["gaveta"];
        scare.flicker = Flicker(room, 2, .52f, hallA, hallB);
        MorgueWallArms(room, scare);
        scare.afterMotionScare = MorgueMask(room);
        // A última seta permanece oculta até o bipe começar.
        scare.startLoopAtEnd = heart = Audio(Node("Bipe cardíaco", room.parent, new Vector3(0,1.15f,43.5f)),
            "monitor", .63f, true, .75f);
        heart.minDistance = 3.5f;
        heart.maxDistance = 25f;
    }

    private void MorgueWallArms(Transform room, ScareEvent scare)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Art/BracoNecroterio.fbx");
        if (model == null) throw new InvalidOperationException("O braço do Necrotério não foi importado.");
        var group = Node("Mãos nas paredes", room, Vector3.zero);
        var material = Mat("Pele das mãos do necrotério", "#776057");
        for (int side = -1; side <= 1; side += 2)
        {
            var wall = Node(side < 0 ? "Braço da parede esquerda" : "Braço da parede direita", group,
                new Vector3(side * 1.12f, side < 0 ? 1.44f : 1.76f, -.105f));
            wall.localRotation = Quaternion.Euler(side < 0 ? -8f : 10f, -side * 155f, side * 16f);
            var reach = Node("Extensão do braço", wall, Vector3.zero);
            var alignment = Node("Eixo da malha", reach, Vector3.zero);
            var mesh = UnityEngine.Object.Instantiate(model, alignment, false);
            foreach (var renderer in mesh.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterial = material;
            var sample = mesh.GetComponentInChildren<MeshFilter>();
            Vector3 center = alignment.InverseTransformPoint(sample.transform.TransformPoint(sample.sharedMesh.bounds.center));
            Vector3 axis = Vector3.forward * Mathf.Sign(center.z);
            if (Mathf.Abs(center.y) > Mathf.Abs(center.z))
                axis = Vector3.up * Mathf.Sign(center.y);
            if (Mathf.Abs(center.x) > Mathf.Max(Mathf.Abs(center.y), Mathf.Abs(center.z)))
                axis = Vector3.right * Mathf.Sign(center.x);
            alignment.localRotation = Quaternion.FromToRotation(axis, Vector3.forward);
            if (side > 0) alignment.localScale = new Vector3(-1f, 1f, 1f);

            var motion = wall.gameObject.AddComponent<MFWallReach>();
            motion.arm = reach;
            motion.delay = side < 0 ? .04f : .36f;
            motion.distance = side < 0 ? .83f : .78f;

            var sound = Audio(wall, "maos_na_parede", .69f, spatial: 1f);
            sound.pitch = side < 0 ? .88f : 1.08f;
            sound.maxDistance = 9f;
            sound.playOnAwake = true;
            Lamp("Luz das mãos", group, new Vector3(side * .68f, 2.10f, -.73f), Hex("#B4CECC"), .92f, 2.9f);
        }
        group.gameObject.SetActive(false);
        scare.showAfterMotion = Only(group);
        scare.hideAtEnd = Only(group);
        scare.holdSeconds = 5.8f;
    }

    private ScareEvent MorgueMask(Transform room)
    {
        var trigger = Node("Susto da máscara", room, Vector3.zero).gameObject.AddComponent<ScareEvent>();
        var mask = Node("Máscara à espreita", room, new Vector3(0, 1.56f, .30f));
        var model = MountFreeprop("horrormask", mask, Vector3.zero, new Vector3(.38f, .52f, .24f),
            "None_albedo", "None_normal");
        if (model == null) return null;
        var facing = Quaternion.Euler(0f, 180f, 0f);
        model.SetLocalPositionAndRotation(facing * model.localPosition, facing);
        Lamp("Luz breve da máscara", mask, new Vector3(0, .28f, -.41f), Hex("#DDE6DF"), 1.2f, 1.45f);
        trigger.source = Audio(mask, null, .65f, spatial: 1f);
        trigger.source.minDistance = .68f;
        trigger.source.maxDistance = 6f;
        trigger.sound = audio["grito"];
        trigger.delay = 2.65f;
        trigger.activate = Only(mask);
        trigger.movingObject = mask;
        trigger.viewerClearance = .68f;
        trigger.centerOnViewerGaze = true;
        trigger.localMotionOffset = new Vector3(0, .04f, -1.32f);
        trigger.moveSeconds = .16f;
        trigger.pauseAtEndOfMotion = .48f;
        trigger.hideAfterMotion = Only(mask);
        trigger.holdSeconds = 0f;
        mask.gameObject.SetActive(false);
        return trigger;
    }

    private void MakeLockedDoor(Transform corridor)
    {
        var room = Node("Falsa Almoxarifado", corridor, new Vector3(1.80f,0,10.25f));
        room.localRotation = Quaternion.Euler(0,90,0);
        Box("Fundo almoxarifado", room, new Vector3(0,1.50f,.72f), new Vector3(1.43f,3f,.16f), dark);
        var locked = MakeDoor(room, "ALMOXARIFADO");
        locked.locked = true;
        locked.startsAvailable = true;
        locked.handleSound = audio["batidas"];
        locked.scare = Node("Voz de dentro", room, new Vector3(0,1.3f,.35f)).gameObject.AddComponent<ScareEvent>();
        locked.scare.delay = .66f;
        locked.scare.source = Audio(locked.scare.transform, null, .8f, spatial: 1f);
        locked.scare.sound = audio["ocupado"];
    }

    private void MakeFinalRoom(Transform corridor, Transform markers)
    {
        var room = Node("13 Quarto 13", corridor, new Vector3(0,0,42f));
        Box("Parede final esquerda", corridor, new Vector3(-1.245f,1.5f,42),
            new Vector3(1.11f,3f,.18f), wall);
        Box("Parede final direita", corridor, new Vector3(1.245f,1.5f,42),
            new Vector3(1.11f,3f,.18f), wall);
        Box("Verga final", corridor, new Vector3(0,2.625f,42), new Vector3(1.38f,.75f,.18f), wall);
        Shell("Quarto 13", room, 4f, 3f, 4f, 2f, true);
        doors[6] = MakeDoor(room, "13  QUARTO 13");
        doors[6].finalDoor = true;
        doors[6].prerequisites = doors.Take(6).ToArray();

        Bed(room, new Vector3(0,0,2.68f));
        var mattress = Finish(Surface.Reboco, .69f, 1.82f);
        Box("Colchão da cama vazia", room, new Vector3(0,.66f,2.68f), new Vector3(.69f,.13f,1.83f), mattress);
        Box("Travesseiro", room, new Vector3(0,.759f,3.39f),
            new Vector3(.54f,.08f,.33f), paper);
        Sign(room, new Vector3(0,1.78f,3.86f), "PACIENTE 013\nINTERNAÇÃO • DIA 03", 2.15f, .52f, .37f);
        var cabinet = Node("Criado-mudo hospitalar", room, new Vector3(-.83f,0,2.68f));
        var hardware = Finish(Surface.Metal, .52f, .93f);
        Box("Gabinete", cabinet, new Vector3(0,.355f,0), new Vector3(.49f,.59f,.47f), trim);
        Box("Tampo", cabinet, new Vector3(0,.675f,0), new Vector3(.54f,.06f,.51f), ivory);
        Box("Pulseira do paciente 013", cabinet, new Vector3(.11f,.72f,-.06f), new Vector3(.125f,.025f,.071f), mint);
        Box("Gaveta", cabinet, new Vector3(0,.53f,-.241f), new Vector3(.44f,.17f,.028f), trim);
        Box("Puxador", cabinet, new Vector3(0,.53f,-.268f), new Vector3(.15f,.028f,.034f), hardware);
        Box("Rodapé", cabinet, new Vector3(0,.035f,0), new Vector3(.43f,.07f,.41f), dark);
        var coat = Mat("Casaco de Helena", "#476581");
        ApplyNormal(coat, "Assets/Quarto13/Art/Helena/Algodao-Normal.jpg");
        Ball("Casaco azul dobrado", room, new Vector3(-.82f,.767f,2.68f),
            new Vector3(.40f,.13f,.33f), coat);
        Ball("Manga dobrada", room, new Vector3(-.89f,.801f,2.67f),
            new Vector3(.18f,.061f,.25f), coat);
        Box("Bala de hortelã", room, new Vector3(-.66f,.716f,2.50f),
            new Vector3(.042f,.022f,.034f), mint);
        var stand = Node("Suporte do monitor cardíaco", room, new Vector3(.99f,0,2.67f));
        Box("Base do suporte", stand, new Vector3(0,.052f,0), new Vector3(.46f,.065f,.42f), rubber);
        Box("Coluna do suporte", stand, new Vector3(0,.53f,0), new Vector3(.085f,.93f,.085f), hardware);
        Box("Bandeja do suporte", stand, new Vector3(0,1.0f,0), new Vector3(.56f,.04f,.38f), hardware);
        Box("Monitor", room, new Vector3(.99f,1.25f,2.67f), new Vector3(.58f,.47f,.30f), dark);
        Box("Tela verde", room, new Vector3(.99f,1.27f,2.502f), new Vector3(.49f,.32f,.024f), glass);
        var points = new[] { new Vector3(.78f,1.27f,2.479f), new Vector3(.91f,1.27f,2.479f),
            new Vector3(.96f,1.38f,2.479f), new Vector3(1.04f,1.16f,2.479f),
            new Vector3(1.09f,1.27f,2.479f), new Vector3(1.20f,1.27f,2.479f) };
        for (int index = 1; index < points.Length; index++)
            Stick("Traçado cardíaco", room, points[index-1], points[index], .026f, mint);
        Stick("Fio solto do monitor", room, new Vector3(.96f,1.05f,2.57f), new Vector3(.92f,.21f,2.55f), .028f, dark);
        bedsideLight = Lamp("Luz junto à cama", room, new Vector3(.25f,2.74f,2.68f), Hex("#CDEBD5"), 6.7f, 5f);
        bedsideLight.enabled = false;
        bedside = Node("Destino ao pé da cama", markers, new Vector3(.67f,1.6f,42.75f));
        grandmother = Audio(Node("Voz de Vó Helena", room, new Vector3(-.8f,1.6f,2.4f)),
            "avo", .8f, spatial: .50f);
    }

    private DoorInteractable MakeDoor(Transform room, string title, bool useBlueDoor = false)
    {
        var entry = Node("Entrada", room, Vector3.zero);
        Box("Batente E", entry, new Vector3(-.68f,1.13f,-.025f), new Vector3(.105f,2.26f,.22f), rubber);
        Box("Batente D", entry, new Vector3(.68f,1.13f,-.025f), new Vector3(.105f,2.26f,.22f), rubber);
        Box("Batente superior", entry, new Vector3(0,2.22f,-.025f), new Vector3(1.45f,.13f,.22f), rubber);
        var hinge = Node("Dobradiça", entry, new Vector3(-.62f,0,0));
        if (useBlueDoor)
            MakeBlueDoor(hinge);
        else if (!(title.Contains("ALMOXARIFADO") && MountFreeprop("hospital-door-old-free", hinge,
            new Vector3(.62f,1.08f,0), new Vector3(1.24f,2.16f,.12f), "BaseColor", "Normal", "leaf.fbx") != null)
            && storeProps?.MountDoor(hinge) == null)
        {
            Box("Folha", hinge, new Vector3(.62f,1.08f,0), new Vector3(1.24f,2.16f,.085f), trim);
            Box("Chapa inferior", hinge, new Vector3(.62f,.21f,-.053f), new Vector3(1.13f,.30f,.021f), Finish(Surface.Metal,1.13f,.3f));
            Box("Moldura do visor", hinge, new Vector3(.62f,1.65f,-.048f), new Vector3(.407f,.535f,.023f), rubber);
            Box("Visor escuro", hinge, new Vector3(.62f,1.65f,-.055f), new Vector3(.35f,.48f,.037f), glass);
            Box("Maçaneta", hinge, new Vector3(1.04f,1.02f,-.11f), new Vector3(.19f,.062f,.11f), amber);
        }
        if (title.Contains("CONSULTÓRIO") || title.Contains("NECROTÉRIO")) hinge.localRotation = Quaternion.Euler(0,-9,0);
        var targetPoint = Node("Alvo da porta", hinge, new Vector3(.62f,1.07f,0));
        var door = entry.gameObject.AddComponent<DoorInteractable>();
        door.hinge = hinge;
        door.target = Target(targetPoint, new Vector3(1.22f,2.14f,.15f));
        door.openAngle = -104f;
        door.audioSource = Audio(entry, "porta", .34f, spatial: 1f);
        Sign(entry, new Vector3(0,2.48f,-.128f), title, 1.60f, .27f, .31f);
        return door;
    }

    private GameObject MakeArrow(Transform parent, Vector3 position, int i, Transform destination)
    {
        var arrow = Node($"Seta {i + 1:00}", parent, position);
        var arrowBase = Box("Base", arrow, new Vector3(0,-.27f,0), new Vector3(1.08f,.12f,.70f), rubber);
        arrowBase.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        var left = Box("Traço esquerdo", arrow, new Vector3(-.15f,-.17f,0), new Vector3(.12f,.035f,.46f), mint);
        var right = Box("Traço direito", arrow, new Vector3(.15f,-.17f,0), new Vector3(.12f,.035f,.46f), mint);
        left.localRotation = Quaternion.Euler(0,45,0);
        right.localRotation = Quaternion.Euler(0,-45,0);
        Label("Número", arrow, new Vector3(0,.04f,-.023f), i == 6 ? "13" : $"{i+1:00}",
            .39f, Hex("#BDF7EA"));
        Target(arrow, new Vector3(1.22f,.89f,.78f));
        var teleport = arrow.gameObject.AddComponent<VRTeleportPoint>();
        teleport.destination = destination;
        teleport.destinationDoor = doors[i];
        teleport.arrivalHint = hints[i];
        return arrow.gameObject;
    }

    private void Shell(string name, Transform root, float width, float height, float depth,
        float center, bool openFront = false)
    {
        Box("Piso", root, new Vector3(0,-.10f,center),new Vector3(width,.2f,depth), floor);
        if (openFront)
            SurfacePanel("Revestimento do piso", root, new Vector3(0,.006f,center),
                new Vector2(width-.16f, depth-.04f), Quaternion.Euler(90,0,0), Surface.Terrazzo);
        Box("Teto", root, new Vector3(0,height+.10f,center),new Vector3(width,.2f,depth), dark);
        Box("Parede de fundo", root, new Vector3(0,height/2,center+depth/2),
            new Vector3(width,height,.18f),wall);
        for (int side = -1; side <= 1; side += 2)
        {
            Box("Parede lateral", root, new Vector3(side*width/2,height/2,center),new Vector3(.18f,height,depth),wall);
            if (openFront)
                Box("Parede frontal lateral", root, new Vector3(side*(width/2+.69f)/2,height/2,center-depth/2),
                    new Vector3(width/2-.69f,height,.16f),wall);
        }
        if (!openFront)
            Box(name + " — parede frontal", root, new Vector3(0,height/2,center-depth/2),
                new Vector3(width,height,.18f),wall);
    }

    private void Bed(Transform parent, Vector3 position)
    {
        var bed = Node("Maca", parent, position);
        if (storeProps?.MountBed(bed) == true) return;
        Box("Chassi", bed, new Vector3(0,.41f,0), new Vector3(.80f,.18f,1.91f), trim);
        Box("Colchão", bed, new Vector3(0,.61f,0), new Vector3(.83f,.19f,1.89f), ivory);
        Box("Travesseiro", bed, new Vector3(0,.74f,.63f), new Vector3(.55f,.12f,.35f), paper);
        foreach (int x in new[] { -1,1 })
        foreach (int z in new[] { -1,1 })
            Box("Pé da maca", bed, new Vector3(x*.31f,.21f,z*.74f), new Vector3(.09f,.40f,.09f), rubber);
    }

    private void MakeMaterials()
    {
        wall = Mat("Parede", "#7D9290");
        trim = Mat("Verde hospitalar", "#395D5B");
        floor = Mat("Piso", "#667673");
        ivory = Mat("Equipamento bege", "#BCC5AC");
        glass = Mat("Vidro escuro", "#22363C", true);
        dark = Mat("Sombra", "#19232A", true);
        rubber = Mat("Borracha", "#232A2D");
        amber = Mat("Latão", "#D7AB64", true);
        mint = Mat("Sinalização", "#94D6BC", true);
        paper = Mat("Pano claro", "#CFD1BD", true);
        oxide = Mat("Vermelho opaco", "#AD523B", true);
    }

    private static void ConfigurePipeline()
    {
        string path = Generated + "/Quarto13_URP.asset";
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
        if (pipeline == null)
        {
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, Generated + "/Quarto13_Renderer.asset");
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, path);
        }

        pipeline.msaaSampleCount = 2;
        pipeline.renderScale = 1f;
        pipeline.shadowDistance = 0f;
        pipeline.maxAdditionalLightsCount = 4;
        var data = new SerializedObject(pipeline);
        var additionalLights = data.FindProperty("m_AdditionalLightsRenderingMode");
        if (additionalLights != null) additionalLights.intValue = (int)LightRenderingMode.PerPixel;
        data.ApplyModifiedPropertiesWithoutUndo();
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        EditorUtility.SetDirty(pipeline);
    }

    private Material Mat(string name, string color, bool unlit = false)
    {
        var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        if (shader == null) throw new InvalidOperationException("Shader URP ausente. Verifique o Package Manager.");
        var material = GetMaterial(name, shader);
        material.SetColor("_BaseColor", Hex(color));
        if (!unlit) material.SetFloat("_Smoothness", .13f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private Material GetMaterial(string name, Shader shader)
    {
        string path = $"{Generated}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(shader) { name = name };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private Material FadeMaterial()
    {
        var material = Mat("Fade preto", "#000000", true);
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_ZWrite", 0f);
        material.SetFloat("_ZTest", (float)CompareFunction.Always);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = 3900;
        material.SetColor("_BaseColor", new Color(0,0,0,0));
        EditorUtility.SetDirty(material);
        return material;
    }

    private Material CaptionMaterial()
    {
        var overlay = Shader.Find("TextMeshPro/Distance Field Overlay");
        var material = GetMaterial("Legenda estéreo", overlay != null ? overlay : font.material.shader);
        material.CopyPropertiesFromMaterial(font.material);
        material.shader = overlay != null ? overlay : font.material.shader;
        material.renderQueue = 4000;
        EditorUtility.SetDirty(material);
        return material;
    }

    private Material NoiseMaterial()
    {
        string path = $"{Generated}/Estatica.asset";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null)
        {
            var random = new System.Random(13);
            texture = new Texture2D(64, 48, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[64 * 48];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte value = (byte)random.Next(i / 64 % 5 == 0 ? 68 : 8, 172);
                pixels[i] = new Color32(value, value, value, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            AssetDatabase.CreateAsset(texture, path);
        }
        var material = Mat("Ruído TV", "#DBFAEF", true);
        material.SetTexture("_BaseMap",texture);
        return material;
    }

    private Light Lamp(string name, Transform parent, Vector3 position, Color color, float strength, float range)
    {
        var light = Node(name,parent,position).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.lightmapBakeType = LightmapBakeType.Realtime;
        light.shadows = LightShadows.None;
        light.intensity = strength;
        light.range = range;
        light.color = color;
        return light;
    }

    private static FlickerLight Flicker(Transform node, int pulses, float off, params Light[] lights)
    {
        var flicker = node.gameObject.AddComponent<FlickerLight>();
        flicker.pulses = pulses;
        flicker.offSeconds = off;
        flicker.onSeconds = .50f;
        flicker.lights = lights;
        return flicker;
    }

    private AudioSource Audio(Transform obj, string key, float volume, bool loop = false, float spatial = 0f)
    {
        var source = obj.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = spatial;
        source.volume = volume;
        source.minDistance = 2.1f;
        source.maxDistance = 16f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.dopplerLevel = 0f;
        if (key != null) source.clip = audio[key];
        return source;
    }

    private TMP_Text Label(string name, Transform parent, Vector3 position, string text, float size, Color color)
    {
        var label = Node(name, parent, position).gameObject.AddComponent<TextMeshPro>();
        label.font = font;
        label.fontSize = size * 10;
        label.text = text;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.renderer.shadowCastingMode = ShadowCastingMode.Off;
        label.rectTransform.sizeDelta = new Vector2(8,2);
        return label;
    }

    private void Sign(Transform parent, Vector3 position, string text, float width, float height, float fontSize)
    {
        var panel = Node("Placa", parent, position);
        Box("Base", panel, Vector3.zero, new Vector3(width,height,.07f), dark);
        Box("Friso esmaltado", panel, new Vector3(0, height*.47f,-.039f),
            new Vector3(width*.94f,.014f,.011f), amber);
        var label = Label("Inscrição", panel, Vector3.back*.043f, text, fontSize, Hex("#EBE0C6"));
        label.fontWeight = FontWeight.Medium;
        label.characterSpacing = 1f;
        label.ForceMeshUpdate(true);
        var bounds = label.textBounds.size;
        float fit = Mathf.Min(1, Mathf.Min(width*.89f / Mathf.Max(.001f, bounds.x),
            height*.75f / Mathf.Max(.001f, bounds.y)));
        label.transform.localScale = Vector3.one * fit;
    }

    private BoxCollider Target(Transform node, Vector3 size)
    {
        node.gameObject.layer = interactive;
        var box = node.gameObject.AddComponent<BoxCollider>();
        box.size = size;
        box.isTrigger = true;
        return box;
    }

    private static Transform Node(string name, Transform parent, Vector3 local)
    {
        var node = new GameObject(name).transform;
        node.SetParent(parent,false);
        node.localPosition = local;
        return node;
    }

    private static Transform Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        => Primitive(PrimitiveType.Cube, name, parent, position, scale, material);

    private static Transform Ball(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        => Primitive(PrimitiveType.Sphere, name, parent, position, scale, material);

    private static void Stick(string name, Transform parent, Vector3 from, Vector3 to, float width, Material material)
    {
        var stick = Box(name,parent,(from + to) * .5f,new Vector3(width,(to - from).magnitude,width),material);
        stick.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
    }

    private static Transform Primitive(PrimitiveType type, string name, Transform parent, Vector3 local,
        Vector3 scale, Material material)
    {
        var node = GameObject.CreatePrimitive(type);
        node.name = name;
        node.transform.SetParent(parent,false);
        node.transform.localPosition = local;
        node.transform.localScale = scale;
        node.GetComponent<MeshRenderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(node.GetComponent<Collider>());
        return node.transform;
    }

    private static Color Hex(string literal)
    {
        ColorUtility.TryParseHtmlString(literal,out var result);
        return result;
    }

    private static GameObject[] Only(Transform node) => new[] { node.gameObject };

    private static int EnsureInteractiveLayer()
    {
        int layer = LayerMask.NameToLayer("Interactive");
        if (layer != -1) return layer;
        var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        var tags = new SerializedObject(settings[0]);
        var layers = tags.FindProperty("layers");
        for (int index = 8; index < layers.arraySize; index++)
        {
            var item = layers.GetArrayElementAtIndex(index);
            if (!string.IsNullOrEmpty(item.stringValue)) continue;
            item.stringValue = "Interactive";
            tags.ApplyModifiedPropertiesWithoutUndo();
            return index;
        }
        throw new InvalidOperationException("Não há um slot livre para a layer Interactive.");
    }
}
