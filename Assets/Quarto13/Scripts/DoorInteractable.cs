using System.Collections;
using UnityEngine;

public sealed class DoorInteractable : MonoBehaviour
{
    public Transform hinge;
    public Collider target;
    public float openAngle = 100f;
    [Min(0.01f)] public float openingTime = 0.85f;
    public bool startsAvailable;
    public bool locked;
    public bool finalDoor;
    public DoorInteractable[] prerequisites;
    public ScareEvent scare;
    public GameObject nextArrow;
    public AudioSource audioSource;
    public AudioClip handleSound;
    public bool IsOpen { get; private set; }
    private bool opening;
    private bool lockedPlayed;

    private void Awake() => SetAvailable(startsAvailable);

    public void SetAvailable(bool value) => target.enabled = value && !IsOpen && !opening;

    public void Open(VRGazeInteractor flow)
    {
        if (opening || IsOpen || !target.enabled) return;

        if (locked)
        {
            if (lockedPlayed) return;
            lockedPlayed = true;
            if (handleSound != null) audioSource.PlayOneShot(handleSound);
            if (scare != null) scare.Trigger();
            flow.Show("Tá ocupado!", 3f);
            return;
        }

        if (prerequisites != null)
            foreach (var door in prerequisites)
                if (door == null || !door.IsOpen) return;

        opening = true;
        flow.Show("");
        target.enabled = false;
        if (audioSource != null && audioSource.clip != null) audioSource.Play();
        if (finalDoor) flow.BeginEnding();
        StartCoroutine(RotateDoor(flow));
    }

    private IEnumerator RotateDoor(VRGazeInteractor flow)
    {
        Quaternion start = hinge.localRotation;
        Quaternion finish = start * Quaternion.Euler(0f, openAngle, 0f);
        for (float time = 0f; time < openingTime; time += Time.deltaTime)
        {
            hinge.localRotation = Quaternion.Slerp(start, finish,
                Mathf.SmoothStep(0f, 1f, time / openingTime));
            yield return null;
        }

        hinge.localRotation = finish;
        IsOpen = true;
        opening = false;
        if (finalDoor)
        {
            flow.PlayEnding();
            yield break;
        }

        // O evento termina antes que a seta seguinte possa ser selecionada.
        if (scare != null) yield return scare.Trigger(flow.transform);
        if (nextArrow != null)
        {
            nextArrow.SetActive(true);
            flow.ShowNextArrow();
        }
    }
}
