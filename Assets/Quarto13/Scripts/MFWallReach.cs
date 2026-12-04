using UnityEngine;

public sealed class MFWallReach : MonoBehaviour
{
    public Transform arm;
    [Min(0f)] public float delay;
    [Min(.1f)] public float distance = 1.5f;

    private float elapsed;

    private void OnEnable()
    {
        elapsed = 0f;
        arm.localScale = new Vector3(1f, 1f, .025f);
        arm.localRotation = Quaternion.identity;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float time = Mathf.Max(0f, elapsed - delay);
        float extension = Mathf.SmoothStep(.025f, distance, time / .73f);
        float sway = Mathf.SmoothStep(0f, 1f, time / .95f);
        arm.localScale = new Vector3(1f, 1f, extension + sway * .047f * Mathf.Sin(time * 5.7f));
        arm.localRotation = Quaternion.Euler(sway * 7f * Mathf.Sin(time * 4.2f), 0f,
            sway * 6f * Mathf.Sin(time * 6.1f));
    }
}
