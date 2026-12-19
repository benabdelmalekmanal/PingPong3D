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
    private Rigidbody ball;
    private PingPongBall ballFlight;
    private Vector3 bladeAngularVelocity;
    private InputAction move;
    private AIPaddle computer;
    private Vector3 lateralAxis, courtForward, playerRight, bladeOffset;
    private Quaternion readyRotation;
    private Vector3 lanePosition, previousLane, readyPosition;
    private float minPosition, maxPosition;
    private const float SwingDuration = 0.46f;
    private float swingTime = SwingDuration;
    private bool rallyActive, matchLocked;
    private float smashHeight;

    public event System.Action<Vector3> BallReturned;
    public Vector3 CurrentVelocity { get; private set; }
    internal float LaneVelocityZ { get; private set; }
    internal float BladeLaneZ => lanePosition.z + bladeOffset.z;
    public float StrokeSide { get; private set; } = 1f;
    public float Windup { get; private set; }
    public float FollowThrough { get; private set; }
    public float Finish { get; private set; }
    public bool IsSmash => smashHeight > 0f && swingTime < SwingDuration;

    public Vector3 VisualLanePosition => Vector3.Lerp(previousLane, lanePosition,
        (Time.time - Time.fixedTime) / Time.fixedDeltaTime);

    private void Awake()
    {
        if (!(InspectorReferences.Require(this, controls, nameof(controls))
            & InspectorReferences.Require(this, playingHalf, nameof(playingHalf))))
        {
            enabled = false;
            return;
        }

        body = GetComponent<Rigidbody>();
        computer = GetComponent<AIPaddle>();
        lanePosition = previousLane = readyPosition = body.position;
        readyRotation = body.rotation;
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
        courtForward = Vector3.ProjectOnPlane(center - body.position, Vector3.up);
        courtForward = Vector3.ProjectOnPlane(courtForward, lateralAxis).normalized;
        playerRight = Vector3.Cross(Vector3.up, courtForward);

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

    internal void TrackBall(Rigidbody ballBody, Collider blade)
    {
        ball = ballBody;
        ballFlight = ballBody.GetComponent<PingPongBall>();
        bladeOffset = blade.bounds.center - transform.position;
    }

    internal Vector3 BladePointVelocity(Vector3 contact)
        => CurrentVelocity + Vector3.Cross(bladeAngularVelocity, contact - body.position);

    internal void SetMatchLocked(bool locked) => matchLocked = locked;

    internal void ResetForMatch()
    {
        matchLocked = false;
        if (computer)
            computer.ResetPlanning();
        rallyActive = false;
        swingTime = SwingDuration;
        smashHeight = Windup = FollowThrough = Finish = 0f;
        LaneVelocityZ = 0f;
        CurrentVelocity = Vector3.zero;
        bladeAngularVelocity = Vector3.zero;
        lanePosition = previousLane = readyPosition;
        body.position = readyPosition;
        body.rotation = readyRotation;
        transform.SetPositionAndRotation(readyPosition, readyRotation);
    }

    internal void SetRallyActive(bool active) => rallyActive = active;

    internal void NotifyReturn(Vector3 impact)
    {
        if (swingTime >= SwingDuration)
        {
            StrokeSide = Vector3.Dot(impact - lanePosition - bladeOffset, playerRight) >= 0f ? 1f : -1f;
            smashHeight = 0f;
            swingTime = 0.17f;
        }
        else
        {
            swingTime = Mathf.Max(swingTime, 0.17f);
        }
        BallReturned?.Invoke(impact);
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        previousLane = lanePosition;
        float currentPosition = Vector3.Dot(lanePosition, lateralAxis);
        float input = 0f;
        if (!matchLocked)
        {
            input = computer && computer.IsComputerControlled
                ? computer.ReadMovement(BladeLaneZ, lanePosition.x + bladeOffset.x + 0.15f * courtForward.x,
                    courtForward.x, speed, dt)
                : move.ReadValue<float>();
        }
        float target = Mathf.Clamp(currentPosition + input * speed * dt, minPosition, maxPosition);
        Vector3 laneDelta = lateralAxis * (target - currentPosition);
        lanePosition += laneDelta;
        LaneVelocityZ = laneDelta.z / dt;

        if (rallyActive && swingTime >= SwingDuration)
            AnticipateStroke();
        swingTime = Mathf.Min(swingTime + dt, SwingDuration);

        Windup = Ease(0f, 0.09f, swingTime) * (1f - Ease(0.09f, 0.205f, swingTime));
        FollowThrough = Ease(0.09f, 0.235f, swingTime) * (1f - Ease(0.255f, SwingDuration, swingTime));
        // Cross the body after the strike so the blade stays in the manually chosen lane at impact.
        Finish = FollowThrough * Ease(0.235f, 0.335f, swingTime);
        float rise = IsSmash ? smashHeight * FollowThrough + 0.40f * Windup - 0.16f * Finish
            : 0.025f * FollowThrough + 0.14f * Finish - 0.038f * Windup;
        Vector3 displacement = courtForward * (0.16f * FollowThrough + 0.07f * Finish - 0.082f * Windup)
            + playerRight * (StrokeSide * (0.055f * Windup - 0.088f * Finish))
            + Vector3.up * rise;
        Vector3 nextPosition = lanePosition + displacement;
        float pitch = IsSmash ? 34f * FollowThrough + 18f * Finish - 17f * Windup
            : 10f * FollowThrough - 13f * Windup - 12f * Finish;
        Quaternion swing = Quaternion.AngleAxis(StrokeSide * (20f * FollowThrough + 17f * Finish - 24f * Windup), Vector3.up)
            * Quaternion.AngleAxis(pitch, playerRight)
            * Quaternion.AngleAxis(StrokeSide * (12f * Windup - 17f * Finish), courtForward);
        CurrentVelocity = (nextPosition - body.position) / dt;
        Quaternion nextRotation = swing * readyRotation;
        Quaternion turn = nextRotation * Quaternion.Inverse(body.rotation);
        turn.ToAngleAxis(out float degrees, out Vector3 axis);
        if (degrees > 180f)
            degrees -= 360f;
        bladeAngularVelocity = axis * (degrees * Mathf.Deg2Rad / dt);
        body.MovePosition(nextPosition);
        body.MoveRotation(nextRotation);
    }

    private void AnticipateStroke()
    {
        if (!ball)
            return;

        Vector3 velocity = ball.linearVelocity;
        float towardPlayer = -Vector3.Dot(velocity, courtForward);
        if (towardPlayer < 1f)
            return;

        Vector3 toBlade = lanePosition + bladeOffset - ball.position;
        float arrival = -Vector3.Dot(toBlade, courtForward) / towardPlayer;
        if (arrival < 0f || arrival > 0.265f)
            return;

        Vector3 magnus = ballFlight ? ballFlight.EstimateMagnusAcceleration(ball.angularVelocity, velocity) : Vector3.zero;
        Vector3 incoming = velocity * arrival + 0.5f * magnus * arrival * arrival - toBlade;
        if (Mathf.Abs(Vector3.Dot(incoming, playerRight)) > 0.21f)
            return;

        // Estimate height at the forward edge of the swing rather than at the ready blade.
        float strikeTime = Mathf.Max(0f, arrival - 0.15f / towardPlayer);
        float estimatedHeight = ball.position.y + velocity.y * strikeTime
            + 0.5f * (Physics.gravity.y + magnus.y) * strikeTime * strikeTime - (lanePosition.y + bladeOffset.y);
        if (estimatedHeight > 0.63f || ball.position.y < playingHalf.bounds.max.y - 0.025f)
            return;

        smashHeight = estimatedHeight >= 0.22f ? Mathf.Clamp(estimatedHeight, 0.22f, 0.54f) : 0f;
        StrokeSide = smashHeight > 0f || Vector3.Dot(incoming, playerRight) >= 0f ? 1f : -1f;
        swingTime = Mathf.Max(0f, 0.265f - arrival);
    }

    private static float Ease(float from, float to, float time)
        => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, time));
}
