using System.Collections;
using UnityEngine;

public sealed class IntroSequence : MonoBehaviour
{
    public ScreenFader fader;
    public FlickerLight receptionLights;
    public AudioSource bellSound;
    public AudioSource voicemail;
    public AudioSource ringing;
    public AudioSource openingScream;
    public AudioSource lobbyMusic;
    public AudioSource corridorAmbience;
    public Transform corridorStart;
    public GameObject reception;
    public GameObject corridor;
    public Light corridorFlashlight;
    private float voicemailEndsAt;
    public bool IsVoicemailPlaying => Time.time < voicemailEndsAt;

    public float PlayVoicemail(VRGazeInteractor flow)
    {
        float duration = voicemail != null && voicemail.clip != null ? voicemail.clip.length : 8f;
        if (voicemail != null && voicemail.clip != null) voicemail.Play();
        voicemailEndsAt = Time.time + duration;
        flow.Show("Mensagem salva · Vó Helena\nÔ, meu bem. Traz meu casaquinho azul?\nTem uma bala de hortelã no bolso. Pode pegar.\nBeijo da vó.", duration);
        return duration;
    }

    public IEnumerator Play(VRGazeInteractor flow)
    {
        bellSound.Play();
        lobbyMusic.Stop();
        // Quem toca cedo ainda ouve a mensagem inteira, com a recepção visível.
        while (IsVoicemailPlaying)
            yield return null;
        yield return new WaitForSeconds(1.1f);
        receptionLights.Play();
        ringing.Play();
        if (openingScream != null && openingScream.clip != null) openingScream.Play();
        yield return new WaitForSeconds(2f);
        yield return fader.FadeTo(1f, 1.5f);
        // A troca de cenário e o teleporte acontecem com o quadro preto.
        flow.player.position = corridorStart.position;
        reception.SetActive(false);
        corridor.SetActive(true);
        if (corridorFlashlight != null) corridorFlashlight.enabled = true;
        corridorAmbience.Play();
        yield return fader.FadeTo(0f, 2f);
        flow.EnterCorridor();
    }
}
