using System.Collections;
using UnityEngine;

public sealed class EndingSequence : MonoBehaviour
{
    public Transform bedside;
    public ScreenFader fader;
    public AudioSource monitor;
    public AudioSource voice;
    public AudioClip finalNarration;
    public AudioSource ambience;
    public Light bedsideLight;

    public IEnumerator Play(VRGazeInteractor flow)
    {
        // Corte protegido por fade. O ângulo da cabeça continua sob o controle do jogador.
        yield return fader.FadeTo(1f, 0.75f);
        flow.player.position = bedside.position;
        bedsideLight.enabled = true;
        yield return fader.FadeTo(0f, 1f);
        if (!monitor.isPlaying) monitor.Play();
        yield return new WaitForSeconds(4f);
        if (voice.clip != null) voice.Play();
        float speechDuration = voice.clip != null ? Mathf.Max(4.5f, voice.clip.length) : 8f;
        flow.Show("Achou a balinha, meu bem? Eu trouxe seu casaco.\nDessa vez eu espero você acordar. A vó tá aqui.", speechDuration);
        yield return new WaitForSeconds(speechDuration);
        monitor.Stop();
        flow.Show("A cama está vazia. A pulseira tem meu nome.\nQuarto 13. Três dias em coma.\nO paciente sou eu.");
        flow.Speak(finalNarration);
        yield return new WaitForSeconds(finalNarration != null ? Mathf.Max(5f, finalNarration.length) : 5f);
        ambience.Stop();
        yield return fader.FadeTo(1f, 2.5f);
    }
}
