using UnityEngine;

public sealed class VRTeleportPoint : MonoBehaviour
{
    public Transform destination;
    public DoorInteractable destinationDoor;
    public string arrivalHint;

    public void Teleport(Transform player)
    {
        if (!gameObject.activeInHierarchy || destination == null) return;
        // O destino já contém a altura de 1,60 m. Preserve a orientação do visor.
        player.position = destination.position;
        if (destinationDoor != null) destinationDoor.SetAvailable(true);
        gameObject.SetActive(false);
    }
}
