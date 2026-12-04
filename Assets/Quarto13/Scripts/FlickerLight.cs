using System.Collections;
using UnityEngine;

public sealed class FlickerLight : MonoBehaviour
{
    public Light[] lights;
    [Range(1, 2)] public int pulses = 2;
    [Min(0.45f)] public float offSeconds = 0.5f;
    [Min(0.45f)] public float onSeconds = 0.5f;
    private Coroutine pulse;

    public void Play()
    {
        if (pulse == null && isActiveAndEnabled) pulse = StartCoroutine(Pulse());
    }

    private IEnumerator Pulse()
    {
        var original = new bool[lights.Length];
        for (int i = 0; i < lights.Length; i++) original[i] = lights[i].enabled;
        for (int count = 0; count < pulses; count++)
        {
            foreach (var lamp in lights) lamp.enabled = false;
            yield return new WaitForSeconds(offSeconds);
            for (int i = 0; i < lights.Length; i++) lights[i].enabled = original[i];
            yield return new WaitForSeconds(onSeconds);
        }
        pulse = null;
    }
}
