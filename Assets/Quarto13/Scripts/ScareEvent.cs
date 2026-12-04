using System.Collections;
using UnityEngine;

public sealed class ScareEvent : MonoBehaviour
{
    public GameObject[] activate;
    public GameObject[] deactivate;
    public GameObject[] switchOnAfterDark;
    public GameObject[] switchOffAfterDark;
    public GameObject transient;
    [Min(0.01f)] public float transientSeconds = 1f;
    public ParticleSystem particles;
    public AudioSource source;
    public AudioClip sound;
    public AudioClip followUpSound;
    public AudioClip motionSound;
    public AudioSource musicAccent;
    [Min(0f)] public float musicAccentSeconds = 2.5f;
    [Min(0f)] public float delay;
    [Min(0f)] public float darkSwapDelay;
    public FlickerLight flicker;
    public Transform movingObject;
    public Transform endPoint;
    public Vector3 rotationDelta;
    [Min(0.01f)] public float moveSeconds = 1f;
    public Vector3 localMotionOffset;
    [Min(0f)] public float viewerClearance;
    public bool centerOnViewerGaze;
    [Min(0f)] public float movingObjectEyeHeight;
    [Min(0f)] public float motionArcHeight;
    [Min(0f)] public float pauseAtEndOfMotion;
    [Min(0f)] public float returnSeconds;
    public bool playParticlesAfterMotion;
    public Transform secondMovingObject;
    public Vector3 secondRotationDelta;
    public AudioSource startLoopAtEnd;
    public GameObject[] hideAfterMotion;
    public GameObject[] showAfterMotion;
    public ScareEvent afterMotionScare;
    public GameObject reveal;
    [Min(0f)] public float revealAfterSeconds;
    public GameObject[] hideAtEnd;
    public GameObject[] showAtEnd;
    [Min(0f)] public float holdSeconds = 1f;
    private bool fired;

    public Coroutine Trigger(Transform viewer = null)
    {
        if (fired) return null;
        fired = true;
        return StartCoroutine(Play(viewer));
    }

    private IEnumerator Play(Transform viewer)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        SetActive(deactivate, false);
        SetActive(activate, true);
        if (transient != null) StartCoroutine(DisplayTransient());
        if (reveal != null) StartCoroutine(RevealLater());
        if (sound != null && source != null) source.PlayOneShot(sound);
        if (musicAccent != null && musicAccent.clip != null && musicAccentSeconds > 0f)
            StartCoroutine(PlayMusicAccent());
        if (particles != null && !playParticlesAfterMotion) particles.Play();
        if (flicker != null) flicker.Play();
        if (darkSwapDelay > 0f) yield return new WaitForSeconds(darkSwapDelay);
        SetActive(switchOffAfterDark, false);
        SetActive(switchOnAfterDark, true);

        if (movingObject != null)
        {
            Vector3 start = movingObject.localPosition;
            Vector3 finish = endPoint != null
                ? (movingObject.parent != null
                    ? movingObject.parent.InverseTransformPoint(endPoint.position)
                    : endPoint.position)
                : start + localMotionOffset;
            Quaternion startRotation = movingObject.localRotation;
            Quaternion finishRotation = startRotation * Quaternion.Euler(rotationDelta);
            if (viewer != null && viewerClearance > 0f)
            {
                Vector3 away = Vector3.ProjectOnPlane(movingObject.position - viewer.position, Vector3.up);
                if (away.sqrMagnitude > .0001f)
                {
                    Vector3 direction = away.normalized;
                    if (centerOnViewerGaze && Mathf.Abs(viewer.forward.y) < .70f &&
                        Vector3.Dot(direction, viewer.forward) > .40f)
                        direction = viewer.forward;
                    float distance = Mathf.Min(away.magnitude, viewerClearance);
                    Vector3 stop = viewer.position + direction * distance - Vector3.up * movingObjectEyeHeight;
                    Transform parent = movingObject.parent;
                    finish = parent != null ? parent.InverseTransformPoint(stop) : stop;
                    Quaternion facing = Quaternion.LookRotation(direction, Vector3.up);
                    finishRotation = parent != null ? Quaternion.Inverse(parent.rotation) * facing : facing;
                }
            }
            if (motionSound != null && source != null) source.PlayOneShot(motionSound);
            yield return Move(start, finish, startRotation, finishRotation, moveSeconds, motionArcHeight);
            if (pauseAtEndOfMotion > 0f) yield return new WaitForSeconds(pauseAtEndOfMotion);
            if (returnSeconds > 0f)
            {
                yield return Move(finish, start, finishRotation, startRotation, returnSeconds);
            }
        }

        if (secondMovingObject != null)
        {
            Quaternion start = secondMovingObject.localRotation;
            Quaternion finish = start * Quaternion.Euler(secondRotationDelta);
            for (float t = 0f; t < 0.65f; t += Time.deltaTime)
            {
                secondMovingObject.localRotation = Quaternion.Slerp(start, finish, t / 0.65f);
                yield return null;
            }
            secondMovingObject.localRotation = finish;
        }

        SetActive(hideAfterMotion, false);
        SetActive(showAfterMotion, true);
        if (afterMotionScare != null) afterMotionScare.Trigger(viewer);
        if (followUpSound != null && source != null) source.PlayOneShot(followUpSound);
        if (particles != null && playParticlesAfterMotion) particles.Play();
        if (holdSeconds > 0f) yield return new WaitForSeconds(holdSeconds);
        SetActive(hideAtEnd, false);
        SetActive(showAtEnd, true);
        if (startLoopAtEnd != null) startLoopAtEnd.Play();
    }

    private IEnumerator PlayMusicAccent()
    {
        musicAccent.Play();
        yield return new WaitForSeconds(musicAccentSeconds);
        musicAccent.Stop();
    }

    private IEnumerator Move(Vector3 start, Vector3 finish, Quaternion initial, Quaternion final, float duration, float arcHeight = 0f)
    {
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            float fraction = Mathf.SmoothStep(0f, 1f, time / duration);
            movingObject.localPosition = Vector3.Lerp(start, finish, fraction) +
                Vector3.up * (arcHeight * Mathf.Sin(fraction * Mathf.PI));
            movingObject.localRotation = Quaternion.Slerp(initial, final, fraction);
            yield return null;
        }
        movingObject.localPosition = finish;
        movingObject.localRotation = final;
    }

    private IEnumerator DisplayTransient()
    {
        transient.SetActive(true);
        yield return new WaitForSeconds(transientSeconds);
        transient.SetActive(false);
    }

    private IEnumerator RevealLater()
    {
        yield return new WaitForSeconds(revealAfterSeconds);
        reveal.SetActive(true);
    }

    private static void SetActive(GameObject[] objects, bool active)
    {
        if (objects == null) return;
        foreach (var item in objects)
            if (item != null) item.SetActive(active);
    }
}
