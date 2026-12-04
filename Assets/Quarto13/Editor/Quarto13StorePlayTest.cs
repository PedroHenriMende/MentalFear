using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class Quarto13StorePlayTest
{
    private const string Key = "Quarto13.RefinementPlayTest";
    private static readonly string Folder = Path.GetFullPath("../../work/quarto13-capture");
    private static readonly string Photos = Path.Combine(Folder, "gameplay-1.5.0");
    private static readonly string Request = Path.Combine(Folder, "test-refinement.request");
    private static readonly string Status = Path.Combine(Folder, "test-refinement.status");
    private static readonly MethodInfo Interact = typeof(VRGazeInteractor).GetMethod("Interact",
        BindingFlags.Instance | BindingFlags.NonPublic);
    private static VRGazeInteractor flow;
    private static VRTeleportPoint arrow;
    private static DoorInteractable door;
    private static Transform clown;
    private static Vector3 clownStart;
    private static float jumpDistance, enteredAt, clickAt, startedAt;
    private static int phase, passedDoors;
    private static bool scareCaptured, openingScreamPlayed;
    private static Camera camera;
    private static Transform nathan, walkingHip;
    private static Vector3 patrolStart;
    private static Quaternion hipStart;
    private static Transform corridorNathan, corridorHip;
    private static Vector3 corridorPatrolStart;
    private static Quaternion corridorHipStart;

    static Quarto13StorePlayTest() => EditorApplication.update += Update;

    private static void Update()
    {
        if (Application.isBatchMode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
            BuildPipeline.isBuildingPlayer) return;
        if (EditorApplication.isPlaying && SessionState.GetBool(Key, false))
        {
            try { Step(); }
            catch (Exception error) { Finish("FAIL: " + error); }
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Request)) return;
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
        {
            if (!File.Exists(Status)) File.WriteAllText(Status, "WAIT: cena aberta tem alterações não salvas.");
            return;
        }
        File.Delete(Request);
        File.WriteAllText(Status, "RUNNING: abrindo a cena Cardboard com assets.");
        Directory.CreateDirectory(Photos);
        EditorSceneManager.OpenScene(Quarto13StoreProps.PreviewPath);
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    private static void Step()
    {
        if (flow == null)
        {
            flow = UnityEngine.Object.FindFirstObjectByType<VRGazeInteractor>();
            if (flow == null) return;
            camera = flow.GetComponent<Camera>();
            foreach (var item in flow.GetComponents<MonoBehaviour>())
                if (item.GetType().Name == "TrackedPoseDriver") item.enabled = false;
            startedAt = Time.time;
            GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
            clown = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .First(item => item.GetComponentInChildren<SkinnedMeshRenderer>(true) != null && item.name == "Palhaço");
            clownStart = clown.localPosition;
            corridorNathan = roots.SelectMany(root => root.GetComponentsInChildren<MFPatrol>(true))
                .First(actor => actor.name == "Nathan no corredor").transform;
            corridorPatrolStart = corridorNathan.localPosition;
            corridorHip = corridorNathan.GetComponentsInChildren<Transform>(true)
                .First(bone => bone.name.EndsWith("_hip", StringComparison.Ordinal));
            corridorHipStart = corridorHip.localRotation;
            nathan = GameObject.Find("Nathan em ronda")?.transform;
            if (nathan != null)
            {
                patrolStart = nathan.localPosition;
                walkingHip = nathan.GetComponentsInChildren<Transform>()
                    .First(bone => bone.name.EndsWith("_hip", StringComparison.Ordinal));
                hipStart = walkingHip.localRotation;
            }
        }
        if (Time.time - startedAt > 100f) throw new TimeoutException($"Etapa {phase}, portas verificadas: {passedDoors}.");
        if (Time.time - startedAt < .5f) return;
        jumpDistance = Mathf.Max(jumpDistance, Vector3.Distance(clownStart, clown.localPosition));
        switch (phase)
        {
            case 0:
                if (nathan != null && (Vector3.Distance(nathan.localPosition, patrolStart) < .1f ||
                    Quaternion.Angle(walkingHip.localRotation, hipStart) < .03f))
                {
                    if (Time.time - startedAt > 4f) throw new InvalidOperationException("Nathan não percorreu e animou a ronda.");
                    return;
                }
                Snapshot("01-recepcao");
                AimAt(new Vector3(1.85f, 1.19f, -10f));
                Snapshot("02-sala-de-espera");
                AimAndClick(flow.bell.GetComponentInChildren<Collider>().bounds.center);
                if (flow.State != VRGazeInteractor.Phase.Desmaio) throw new InvalidOperationException("Campainha não ativou.");
                phase = 1;
                break;
            case 1:
                if (passedDoors == 0 && flow.bell.IsVoicemailPlaying &&
                    !flow.bell.reception.activeInHierarchy)
                    throw new InvalidOperationException("A recepção fechou antes de o recado terminar.");
                if (passedDoors == 0 && flow.bell.openingScream.isPlaying)
                {
                    if (flow.bell.IsVoicemailPlaying)
                        throw new InvalidOperationException("O grito interrompeu a mensagem de Helena.");
                    openingScreamPlayed = true;
                }
                if (flow.State != VRGazeInteractor.Phase.Corredor) return;
                if (passedDoors == 0 && !openingScreamPlayed)
                    throw new InvalidOperationException("O grito da recepção não tocou.");
                arrow = UnityEngine.Object.FindFirstObjectByType<VRTeleportPoint>();
                if (arrow == null) return;
                if (passedDoors == 0)
                {
                    if (!corridorNathan.gameObject.activeInHierarchy ||
                        Vector3.Distance(corridorNathan.localPosition, corridorPatrolStart) < .25f ||
                        Quaternion.Angle(corridorHip.localRotation, corridorHipStart) < .03f ||
                        Mathf.Abs(corridorNathan.localPosition.x) < .75f)
                        throw new InvalidOperationException("Nathan não caminhou fora do eixo de teleporte do corredor.");
                    var stains = corridorNathan.parent.GetComponentsInChildren<Renderer>()
                        .Count(renderer => renderer.name.StartsWith("Sangue ", StringComparison.Ordinal));
                    if (stains != 6) throw new InvalidOperationException("As marcas de sangue do corredor estão incompletas.");
                    AimAt(new Vector3(0, 1.29f, 10.5f));
                    Snapshot("13-corredor-com-ronda");
                }
                if (passedDoors == 6)
                {
                    AimAt(new Vector3(-3.1f, .92f, 36.2f));
                    Snapshot("06-sanitario");
                }
                door = arrow.destinationDoor;
                AimAndClick(arrow.transform.position);
                enteredAt = Time.time;
                phase = 2;
                break;
            case 2:
                if (Time.time - enteredAt < .55f) return;
                if (arrow.gameObject.activeSelf || Vector3.Distance(flow.player.position, arrow.destination.position) > .05f)
                    throw new InvalidOperationException("A seta não teleportou para o destino.");
                if (!door.target.enabled) throw new InvalidOperationException("A porta não liberou no destino.");
                AimAndClick(door.target.bounds.center + Vector3.up * .18f);
                if (passedDoors == 0 || passedDoors == 3)
                    flow.transform.Rotate(0f, passedDoors == 0 ? 105f : -78f, 0f, Space.World);
                clickAt = Time.time;
                scareCaptured = false;
                phase = 3;
                break;
            case 3:
                if (!door.IsOpen)
                {
                    if (Time.time - clickAt > 2f) throw new InvalidOperationException("A porta não abriu após o clique.");
                    return;
                }
                if (!scareCaptured && passedDoors == 0 &&
                    door.scare.movingObject != null && door.scare.movingObject.gameObject.activeInHierarchy &&
                    door.scare.movingObject.localPosition.z < 1.9f)
                {
                    AimAt(door.scare.movingObject.position + Vector3.up * 1.12f);
                    Snapshot("09-rouparia");
                    scareCaptured = true;
                }
                if (passedDoors == 4)
                {
                    var tvScare = door.scare;
                    Transform creature = tvScare.movingObject;
                    if (creature == null || creature.GetComponentInChildren<Renderer>(true) == null)
                        throw new InvalidOperationException("A TV não tem uma criatura 3D.");
                    if (Time.time - clickAt > 5f)
                        throw new InvalidOperationException("O salto da TV não concluiu.");
                    if (!scareCaptured)
                    {
                        if (!creature.gameObject.activeInHierarchy) return;
                        Vector3 towardCamera = Vector3.ProjectOnPlane(camera.transform.position - creature.position, Vector3.up);
                        if (Mathf.Abs(towardCamera.magnitude - tvScare.viewerClearance) > .035f) return;
                        if (Vector3.Dot(-creature.forward, towardCamera.normalized) < .97f)
                            throw new InvalidOperationException("A criatura não chegou voltada para a câmera.");
                        Vector3 head = creature.position + Vector3.up * tvScare.movingObjectEyeHeight;
                        Vector3 frame = camera.WorldToViewportPoint(head);
                        if (frame.z < .85f || Mathf.Abs(frame.x - .5f) > .18f || Mathf.Abs(frame.y - .5f) > .24f)
                            throw new InvalidOperationException("A criatura não chegou à frente da câmera.");
                        Snapshot("12-salto-da-tv");
                        scareCaptured = true;
                    }
                    if (creature.gameObject.activeInHierarchy) return;
                    if (!tvScare.activate[0].activeInHierarchy)
                        throw new InvalidOperationException("A estática da TV deveria continuar depois do salto.");
                }
                if (passedDoors < 6 && Time.time - clickAt < 1.85f) return;
                if (passedDoors == 0 || passedDoors == 3)
                {
                    var effect = door.scare;
                    bool resolved = passedDoors == 0
                        ? effect.showAfterMotion[0].activeInHierarchy
                        : effect.movingObject.localPosition.z < 1.25f;
                    if (!resolved)
                    {
                        if (Time.time - clickAt > 8f)
                            throw new InvalidOperationException("Susto não concluiu o movimento na sala " + passedDoors);
                        return;
                    }
                    if (passedDoors == 0 && !scareCaptured)
                        throw new InvalidOperationException("A garota não apareceu na Rouparia.");
                    AimAt(passedDoors == 0
                        ? effect.showAfterMotion[0].transform.position
                        : effect.movingObject.position + Vector3.up * .35f);
                    Snapshot(passedDoors == 0 ? "09-casaco" : "10-ronda");
                }
                if (!scareCaptured && passedDoors == 2)
                {
                    if (jumpDistance < 1.9f) return;
                    AimAt(clown.position + Vector3.up * 1.50f);
                    Snapshot("04-pediatria");
                    scareCaptured = true;
                }
                if (passedDoors == 1)
                {
                    var room = door.scare.transform.parent;
                    var actor = room.Find("Horror Girl — dança");
                    var animator = actor != null ? actor.GetComponentInChildren<Animator>() : null;
                    if (animator == null || animator.GetCurrentAnimatorStateInfo(0).normalizedTime < .10f ||
                        room.Find("Médico do consultório") != null || !door.scare.source.isPlaying)
                        throw new InvalidOperationException("A Horror Girl não começou a animação com a música.");
                    Snapshot("14-danca-consultorio");
                }
                if (passedDoors == 5)
                {
                    var room = door.scare.transform.parent;
                    var arms = room.GetComponentsInChildren<MFWallReach>(true);
                    if (arms.Length != 2 || room.GetComponentsInChildren<Renderer>(true)
                            .Any(renderer => renderer.sharedMaterials.Any(material => material != null && material.name == "MutantePele")))
                        throw new InvalidOperationException("O Necrotério deveria ter os dois braços no lugar do mutante.");
                    if (Time.time - clickAt > 6f)
                        throw new InvalidOperationException("Os braços não avançaram a partir das paredes.");
                    if (!scareCaptured)
                    {
                        if (arms.Any(arm => !arm.gameObject.activeInHierarchy || arm.arm.localScale.z < .74f)) return;
                        foreach (var arm in arms)
                        {
                            var target = arm.GetComponentInChildren<MeshRenderer>();
                            AimAt(target.bounds.center);
                            var frame = camera.WorldToViewportPoint(target.bounds.center);
                            if (frame.z < 1f || target.bounds.size.sqrMagnitude < .25f ||
                                Vector3.Distance(camera.transform.position, target.bounds.ClosestPoint(camera.transform.position)) < .75f)
                                throw new InvalidOperationException("O braço invadiu a região da câmera.");
                            Snapshot(arm.transform.localPosition.x < 0f ? "15-mao-esquerda" : "16-mao-direita");
                        }
                        AimAt(room.TransformPoint(new Vector3(0, 1.46f, .92f)));
                        Snapshot("05-necroterio");
                        AimAt(arms[0].GetComponentInChildren<MeshRenderer>().bounds.center);
                        scareCaptured = true;
                    }
                    var maskEvent = door.scare.afterMotionScare;
                    if (maskEvent == null || Time.time - clickAt > 7f)
                        throw new InvalidOperationException("O susto da máscara não foi disparado.");
                    var mask = maskEvent.movingObject;
                    if (!mask.gameObject.activeInHierarchy ||
                        Mathf.Abs(Vector3.Distance(camera.transform.position, mask.position) - maskEvent.viewerClearance) > .035f)
                        return;
                    var view = camera.WorldToViewportPoint(mask.position);
                    if (Mathf.Abs(view.x - .5f) > .08f || Mathf.Abs(view.y - .5f) > .08f || !maskEvent.source.isPlaying)
                        throw new InvalidOperationException("A máscara não chegou ao centro do olhar com o grito.");
                    Snapshot("17-susto-da-mascara");
                }
                passedDoors++;
                File.WriteAllText(Status, $"RUNNING: {passedDoors} portas abertas, avanço do palhaço {jumpDistance:F2} m.");
                phase = passedDoors == 7 ? 4 : 1;
                break;
            case 4:
                if (flow.State != VRGazeInteractor.Phase.Final || jumpDistance < 1.9f)
                    throw new InvalidOperationException($"Final ou salto não confirmado. Avanço: {jumpDistance:F2} m.");
                if (!scareCaptured && Time.time - clickAt > 3.1f)
                {
                    AimAt(new Vector3(.1f, 1.02f, 44.6f));
                    Snapshot("07-quarto-13");
                    scareCaptured = true;
                }
                if (flow.message.text.Contains("O paciente sou eu."))
                {
                    var finalRoom = door.transform.parent;
                    if (finalRoom.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length != 0 ||
                        finalRoom.Find("Colchão da cama vazia") == null)
                        throw new InvalidOperationException("A revelação exige a cama vazia.");
                    Snapshot("08-desfecho");
                    Finish($"PASS: campainha, 7 teleportes, 7 portas, salto de {jumpDistance:F2} m e mensagem final.");
                }
                break;
        }
    }

    private static void AimAndClick(Vector3 point)
    {
        AimAt(point);
        Physics.SyncTransforms();
        Interact.Invoke(flow, null);
    }

    private static void AimAt(Vector3 point) =>
        flow.transform.rotation = Quaternion.LookRotation(point - flow.transform.position);

    private static void Snapshot(string name)
    {
        var target = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            camera.SubmitRenderRequest(new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            File.WriteAllBytes(Path.Combine(Photos, name + ".jpg"), image.EncodeToJPG(91));
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(image);
        }
    }

    private static void Finish(string message)
    {
        SessionState.SetBool(Key, false);
        File.WriteAllText(Status, message);
        EditorApplication.ExitPlaymode();
    }
}
