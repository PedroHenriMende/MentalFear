using System.Collections;
using UnityEngine;

/// <summary>Sincroniza a inclinação de um paciente sentado com a tosse espacial.</summary>
public sealed class SeatedCough : MonoBehaviour
{
    public Transform upperBody;
    public AudioSource sound;
    [Min(0.1f)] public float firstDelay = 2f;
    [Min(1f)] public float interval = 13f;
    public bool doubleCough;

    private Quaternion restingRotation;

    private void OnEnable()
    {
        if (upperBody == null || sound == null || sound.clip == null) return;
        restingRotation = upperBody.localRotation;
        StartCoroutine(CoughPeriodically());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (sound != null) sound.Stop();
        if (upperBody != null && restingRotation != default) upperBody.localRotation = restingRotation;
    }

    private IEnumerator CoughPeriodically()
    {
        yield return new WaitForSeconds(firstDelay);
        while (true)
        {
            sound.Play();
            for (float elapsed = 0f; elapsed < .82f; elapsed += Time.deltaTime)
            {
                float bend = Pulse(elapsed, .025f, .32f);
                if (doubleCough) bend += .73f * Pulse(elapsed, .33f, .29f);
                upperBody.localRotation = restingRotation * Quaternion.Euler(-15f * bend, 0f, 2f * bend);
                yield return null;
            }
            upperBody.localRotation = restingRotation;
            yield return new WaitForSeconds(interval);
        }
    }

    private static float Pulse(float elapsed, float start, float duration)
    {
        float progress = Mathf.Clamp01((elapsed - start) / duration);
        return Mathf.Sin(Mathf.PI * progress);
    }
}
