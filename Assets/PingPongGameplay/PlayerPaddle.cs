using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public sealed class PlayerPaddle : MonoBehaviour
{
    [SerializeField] private InputActionAsset controls;
    [SerializeField] private string actionMap;
    [SerializeField] private BoxCollider playingHalf;
    [SerializeField, Min(0f)] private float speed = 2.25f;

    private Rigidbody body;
    private InputAction move;
    private Vector3 lateralAxis;
    private float minPosition;
    private float maxPosition;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        move = controls?.FindActionMap(actionMap)?.FindAction("Move");

        if (move == null || !playingHalf || !body.isKinematic)
        {
            Debug.LogError("PlayerPaddle requires a Move action, a playing half, and a kinematic Rigidbody.", this);
            enabled = false;
            return;
        }

        Transform side = playingHalf.transform;
        lateralAxis = side.forward;
        Vector3 center = side.TransformPoint(playingHalf.center);
        float halfWidth = Vector3.Project(
            side.TransformVector(Vector3.forward * playingHalf.size.z * 0.5f), lateralAxis).magnitude;

        float paddleMin = 0f;
        float paddleMax = 0f;
        Vector3 absoluteAxis = new Vector3(Mathf.Abs(lateralAxis.x), Mathf.Abs(lateralAxis.y), Mathf.Abs(lateralAxis.z));
        foreach (Collider part in GetComponentsInChildren<Collider>())
        {
            if (!part.enabled || part.isTrigger || part.attachedRigidbody != body)
                continue;

            Bounds bounds = part.bounds;
            float offset = Vector3.Dot(bounds.center - body.position, lateralAxis);
            float extent = Vector3.Dot(bounds.extents, absoluteAxis);
            paddleMin = Mathf.Min(paddleMin, offset - extent);
            paddleMax = Mathf.Max(paddleMax, offset + extent);
        }

        float centerPosition = Vector3.Dot(center, lateralAxis);
        minPosition = centerPosition - halfWidth - paddleMin;
        maxPosition = centerPosition + halfWidth - paddleMax;
    }

    private void OnEnable() => move?.Enable();

    private void OnDisable() => move?.Disable();

    private void FixedUpdate()
    {
        Vector3 current = body.position;
        float currentPosition = Vector3.Dot(current, lateralAxis);
        float target = Mathf.Clamp(
            currentPosition + move.ReadValue<float>() * speed * Time.fixedDeltaTime,
            minPosition, maxPosition);

        body.MovePosition(current + lateralAxis * (target - currentPosition));
    }
}
