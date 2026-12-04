using System.Collections;
using UnityEngine;

public sealed class ScreenFader : MonoBehaviour
{
    public Renderer quad;
    private Material material;
    private float opacity;

    private void Awake()
    {
        material = quad.material;
        Set(0f);
    }

    public IEnumerator FadeTo(float target, float seconds)
    {
        float from = opacity;
        for (float time = 0f; time < seconds; time += Time.unscaledDeltaTime)
        {
            Set(Mathf.Lerp(from, target, time / seconds));
            yield return null;
        }
        Set(target);
    }

    private void Set(float value)
    {
        opacity = Mathf.Clamp01(value);
        material.SetColor("_BaseColor", new Color(0f, 0f, 0f, opacity));
        quad.enabled = opacity > 0f;
    }

    private void OnDestroy()
    {
        if (material != null) Destroy(material);
    }
}
