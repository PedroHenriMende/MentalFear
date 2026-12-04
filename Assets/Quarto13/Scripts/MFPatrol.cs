using UnityEngine;

public sealed class MFPatrol : MonoBehaviour
{
    public Vector3 destination;
    public float speed = .75f;
    public Transform leftArm, rightArm, leftLeg, rightLeg, leftKnee, rightKnee, head, torso;

    private Vector3 start;
    private Vector3 goal;
    private float travelled;

    private void Awake()
    {
        start = transform.localPosition;
        goal = destination;
        FaceDirection();
    }

    private void Update()
    {
        Vector3 next = Vector3.MoveTowards(transform.localPosition, goal, speed * Time.deltaTime);
        travelled += Vector3.Distance(transform.localPosition, next);
        transform.localPosition = next;
        if (next == goal)
        {
            goal = goal == destination ? start : destination;
            FaceDirection();
        }

        if (torso == null) return;
        float stride = travelled * (2f * Mathf.PI / .95f);
        float swing = Mathf.Sin(stride);
        leftLeg.localRotation = Quaternion.Euler(26f * swing, 0f, 0f);
        rightLeg.localRotation = Quaternion.Euler(-26f * swing, 0f, 0f);
        leftKnee.localRotation = Quaternion.Euler(-29f * Mathf.Max(0f, -swing), 0f, 0f);
        rightKnee.localRotation = Quaternion.Euler(-29f * Mathf.Max(0f, swing), 0f, 0f);
        leftArm.localRotation = Quaternion.Euler(-16f * swing, 0f, 7f);
        rightArm.localRotation = Quaternion.Euler(16f * swing, 0f, -7f);
        torso.localRotation = Quaternion.Euler(2f, 5f * swing, 1.5f * swing);
        head.localRotation = Quaternion.Euler(0f, 13f * Mathf.Cos(stride * .5f), 0f);
    }

    private void FaceDirection()
    {
        Vector3 direction = goal - transform.localPosition;
        if (direction.sqrMagnitude > .0001f)
            transform.localRotation = Quaternion.LookRotation(-direction, Vector3.up);
    }
}
