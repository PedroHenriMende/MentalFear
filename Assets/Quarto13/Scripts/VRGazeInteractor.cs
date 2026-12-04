using System.Collections;
using TMPro;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
using Google.XR.Cardboard;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

[RequireComponent(typeof(Camera))]
public sealed class VRGazeInteractor : MonoBehaviour
{
    public enum Phase { Recepcao, Desmaio, Corredor, Final }
    public Transform player;
    public LayerMask interactive;
    [Min(0.1f)] public float reach = 6.5f;
    public IntroSequence bell;
    public EndingSequence ending;
    public TMP_Text message;
    public GameObject messagePanel;
    public AudioSource narration;
    public AudioClip arrivalNarration, corridorNarration;
    public Phase State { get; private set; }
    private Coroutine messageTimer;
    private bool teleporting;

    private void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // Give the phone room to keep up with head movement in stereo.
        Application.targetFrameRate = 60;
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
            pipeline.renderScale = 0.80f;
#endif
        StartCoroutine(ShowReceptionHint(bell.PlayVoicemail(this)));
    }

    private IEnumerator ShowReceptionHint(float duration)
    {
        yield return new WaitForSeconds(duration);
        if (State == Phase.Recepcao)
        {
            ShowArrival();
            Speak(arrivalNarration);
        }
    }

    private void ShowArrival() =>
        Show("<size=77%><color=#C8A16C>HOSPITAL SÃO GABRIEL</color></size>\n" +
            "<size=120%><b>Sertãozinho, SP · Quarto 13</b></size>\nAdiei a visita duas vezes. Hoje eu vim, vó.\nMire na campainha e toque.");

    private void Update()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (Api.IsGearButtonPressed)
        {
            Api.ScanDeviceParams();
            return;
        }
        if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();
        Api.UpdateScreenParams();
#endif
        if (Pressed()) Interact();
    }

    private void Interact()
    {
        if (State == Phase.Desmaio || State == Phase.Final || teleporting) return;

        // O retículo e o clique miram pelo eixo óptico da mesma câmera 3DoF.
        if (!Physics.Raycast(transform.position, transform.forward, out var hit, reach,
                interactive, QueryTriggerInteraction.Collide)) return;

        if (State == Phase.Recepcao)
        {
            if (hit.collider.GetComponentInParent<IntroSequence>() != bell) return;
            State = Phase.Desmaio;
            if (narration != null) narration.Stop();
            if (!bell.IsVoicemailPlaying) Show("");
            StartCoroutine(bell.Play(this));
            return;
        }

        var arrow = hit.collider.GetComponentInParent<VRTeleportPoint>();
        if (arrow != null)
        {
            StartCoroutine(Teleport(arrow));
            return;
        }

        var door = hit.collider.GetComponentInParent<DoorInteractable>();
        if (door != null) door.Open(this);
    }

    private IEnumerator Teleport(VRTeleportPoint arrow)
    {
        teleporting = true;
        Show("");
        // Esconde o salto sem girar a cabeça ou deslocar a câmera continuamente.
        yield return bell.fader.FadeTo(1f, .12f);
        arrow.Teleport(player);
        yield return bell.fader.FadeTo(0f, .20f);
        Show(arrow.arrivalHint, 5.5f);
        teleporting = false;
    }

    public void ShowNextArrow()
        => Show("<size=76%><color=#BCEADB>ROTA LIBERADA</color></size>\nMire na seta verde do corredor.", 4f);

    private static bool Pressed()
    {
#if UNITY_EDITOR
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif UNITY_ANDROID
        return Api.IsTriggerPressed;
#else
        return false;
#endif
    }

    public void EnterCorridor()
    {
        State = Phase.Corredor;
        Show("O bolso direito… Ela sempre guardava a bala ali.", Mathf.Max(3f, Speak(corridorNarration)));
    }

    public void BeginEnding()
    {
        if (State != Phase.Corredor) return;
        State = Phase.Final;
        Show("");
    }

    public void PlayEnding() => StartCoroutine(ending.Play(this));

    public float Speak(AudioClip clip)
    {
        if (narration == null || clip == null) return 0f;
        narration.clip = clip;
        narration.Play();
        return clip.length;
    }

    public void Show(string text, float seconds = 0f)
    {
        if (messageTimer != null) StopCoroutine(messageTimer);
        messageTimer = null;
        SetMessage(text);
        if (seconds > 0f) messageTimer = StartCoroutine(HideAfter(seconds));
    }

    private IEnumerator HideAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        SetMessage("");
        messageTimer = null;
    }

    private void SetMessage(string text)
    {
        message.text = text;
        if (messagePanel != null) messagePanel.SetActive(!string.IsNullOrEmpty(text));
    }
}
