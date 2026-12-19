using UnityEngine;

[DefaultExecutionOrder(50)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public sealed class PingPongBall : MonoBehaviour
{
    [SerializeField] private PlayerPaddle playerOne;
    [SerializeField] private PlayerPaddle playerTwo;
    [SerializeField] private BoxCollider tableHalf;
    [SerializeField] private BoxCollider otherTableHalf;
    [SerializeField] private BoxCollider net;
    [SerializeField] private Collider bladeOne;
    [SerializeField] private Collider bladeTwo;
    [SerializeField] private Collider floor;
    [SerializeField] private Referee referee;
    [SerializeField] private PingPongCharacter servingPlayer;
    [SerializeField] private PingPongCharacter otherPlayer;
    [SerializeField, Min(0f)] private float resetDelay = 1f;
    internal enum ContactCue { Racket, Table, Net }
    internal event System.Action<ContactCue, Vector3, float> ContactSound;

    [Header("Spin")]
    [SerializeField, Min(0f)] private float magnusCoefficient = 0.0000035f;
    [SerializeField, Min(0f)] private float maxSpinRate = 110f;
    [SerializeField, Min(0f)] private float maxMagnusAcceleration = 1.25f;

    private enum RallyState { AwaitingServe, InRally, ResetDelay, MatchOver }

    private Rigidbody body;
    private SphereCollider sphere;
    private RigidbodyInterpolation rallyInterpolation;
    private CollisionDetectionMode rallyCollisionMode;
    private RallyState state;
    private Bounds playingArea;
    private Collider receivingBlade;
    private float radius;
    private float restitution;
    private Vector3 incomingVelocity, incomingSpin;
    private PlayerPaddle lastPaddle;
    private float lastHitTime;
    private int fixedStep;
    private int hitStep = -1;
    private int bounceSoundStep = -1;
    private int netSoundStep = -1;
    private int lastTableStep = -1;
    private RallyRules.Player server, nextServer;
    private PingPongCharacter activeServer;
    internal RallyRules.Player OpeningServer { get; private set; }
    internal Rigidbody Body => body;
    internal float BallRadius => radius;
    internal float TableRestitution => restitution;
    internal bool IsRallyLive => state == RallyState.InRally;
    internal bool IsReadyForServe => isActiveAndEnabled && state == RallyState.AwaitingServe;
    internal RallyRules.Player CurrentServer => server;
    internal Bounds TableBounds { get; private set; }

    private bool serveQueued;
    private float? queuedServeLane;

    internal void QueueServe(float? targetLane = null)
    {
        serveQueued = true;
        queuedServeLane = targetLane;
    }

    internal void CancelQueuedServe()
    {
        serveQueued = false;
        queuedServeLane = null;
    }

    private float resetRemaining;

    private void Awake()
    {
        if (!(InspectorReferences.Require(this, playerOne, nameof(playerOne))
            & InspectorReferences.Require(this, playerTwo, nameof(playerTwo))
            & InspectorReferences.Require(this, tableHalf, nameof(tableHalf))
            & InspectorReferences.Require(this, otherTableHalf, nameof(otherTableHalf))
            & InspectorReferences.Require(this, net, nameof(net))
            & InspectorReferences.Require(this, bladeOne, nameof(bladeOne))
            & InspectorReferences.Require(this, bladeTwo, nameof(bladeTwo))
            & InspectorReferences.Require(this, floor, nameof(floor))
            & InspectorReferences.Require(this, referee, nameof(referee))
            & InspectorReferences.Require(this, servingPlayer, nameof(servingPlayer))
            & InspectorReferences.Require(this, otherPlayer, nameof(otherPlayer))))
        {
            enabled = false;
            return;
        }

        body = GetComponent<Rigidbody>();
        sphere = GetComponent<SphereCollider>();
        rallyInterpolation = body.interpolation;
        rallyCollisionMode = body.collisionDetectionMode;
        radius = sphere.bounds.extents.x;
        body.maxAngularVelocity = maxSpinRate;
        restitution = sphere.sharedMaterial ? sphere.sharedMaterial.bounciness : 0.89f;
        if (!referee.HasTableHalves(tableHalf, otherTableHalf)
            || !((servingPlayer.Paddle == playerOne && otherPlayer.Paddle == playerTwo)
                || (servingPlayer.Paddle == playerTwo && otherPlayer.Paddle == playerOne)))
        {
            Debug.LogError("PingPongBall tableHalf, otherTableHalf, servingPlayer or otherPlayer assignments do not match the referee and paddles.", this);
            enabled = false;
            return;
        }

        playerOne.TrackBall(body, bladeOne);
        playerTwo.TrackBall(body, bladeTwo);
        OpeningServer = servingPlayer.Paddle == playerOne ? RallyRules.Player.Player1 : RallyRules.Player.Player2;
        nextServer = OpeningServer;

        Bounds table = tableHalf.bounds;
        table.Encapsulate(otherTableHalf.bounds);
        TableBounds = table;
        float minX = Mathf.Min(bladeOne.bounds.min.x, bladeTwo.bounds.min.x) - 0.52f;
        float maxX = Mathf.Max(bladeOne.bounds.max.x, bladeTwo.bounds.max.x) + 0.52f;
        playingArea.SetMinMax(new Vector3(minX, floor.bounds.max.y - 0.25f, table.min.z - 0.32f),
            new Vector3(maxX, table.max.y + 2.5f, table.max.z + 0.32f));
    }

    private void Start() => ReturnToHand();

    private void OnEnable()
    {
        if (referee)
            referee.RallyEnded += EndRally;
    }

    private void OnDisable()
    {
        if (referee)
            referee.RallyEnded -= EndRally;
    }

    private void FixedUpdate()
    {
        fixedStep++;
        switch (state)
        {
            case RallyState.AwaitingServe:
                if (serveQueued)
                    LaunchServe();
                break;
            case RallyState.InRally:
                if (!playingArea.Contains(body.position))
                    referee.ReportTerminal(RallyRules.PointReason.OutOfBounds);
                else if (body.IsSleeping())
                    referee.ReportTerminal(RallyRules.PointReason.BallStopped);
                else
                    referee.CheckEndLine(body.position, body.linearVelocity, radius);
                if (state == RallyState.InRally)
                    ApplyMagnus();
                break;
            case RallyState.ResetDelay:
                resetRemaining -= Time.fixedDeltaTime;
                if (resetRemaining <= 0.0001f)
                    ReturnToHand();
                break;
        }
        incomingVelocity = body.linearVelocity;
        incomingSpin = body.angularVelocity;
    }

    private void ApplyMagnus()
    {
        ClampSpin();
        body.AddForce(MagnusForce(body.angularVelocity, body.linearVelocity), ForceMode.Force);
    }

    internal Vector3 EstimateMagnusAcceleration(Vector3 spin, Vector3 velocity)
        => MagnusForce(spin, velocity) / body.mass;

    private Vector3 MagnusForce(Vector3 spin, Vector3 velocity)
    {
        Vector3 magnusForce = magnusCoefficient * Vector3.Cross(spin, velocity);
        return Vector3.ClampMagnitude(magnusForce, body.mass * maxMagnusAcceleration);
    }

    private void LateUpdate()
    {
        if (state == RallyState.AwaitingServe)
            PlaceInHand();
    }

    private void PlaceInHand()
    {
        Vector3 position = activeServer.FreeHandBallPosition(radius);
        body.position = position;
        transform.position = position;
    }

    private void EndRally()
    {
        if (state != RallyState.InRally)
            return;

        state = RallyState.ResetDelay;
        resetRemaining = resetDelay;
        SetRallyActive(false);
    }

    internal void SetNextServer(RallyRules.Player player)
    {
        nextServer = player;
        if (state == RallyState.ResetDelay)
            SetServerPose();
    }

    internal void StopMatch()
    {
        state = RallyState.MatchOver;
        CancelQueuedServe();
        SetRallyActive(false);
        playerOne.SetMatchLocked(true);
        playerTwo.SetMatchLocked(true);
        activeServer.SetHoldingBall(false);
        FreezeBall();
    }

    internal void RestartMatch(RallyRules.Player firstServer)
    {
        playerOne.ResetForMatch();
        playerTwo.ResetForMatch();
        servingPlayer.SnapToReady();
        otherPlayer.SnapToReady();
        nextServer = firstServer;
        ReturnToHand();
    }

    private void SetServerPose()
    {
        server = nextServer;
        activeServer = server == OpeningServer ? servingPlayer : otherPlayer;
        receivingBlade = server == RallyRules.Player.Player1 ? bladeTwo : bladeOne;
        servingPlayer.SetHoldingBall(activeServer == servingPlayer);
        otherPlayer.SetHoldingBall(activeServer == otherPlayer);
    }

    private void FreezeBall()
    {
        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        sphere.enabled = false;
        body.interpolation = RigidbodyInterpolation.None;
        body.collisionDetectionMode = CollisionDetectionMode.Discrete;
        body.isKinematic = true;
    }

    private void ReturnToHand()
    {
        FreezeBall();
        SetServerPose();
        PlaceInHand();
        SetRallyActive(false);
        CancelQueuedServe();
        lastPaddle = null;
        hitStep = -1;
        lastTableStep = -1;
        referee.PrepareServe(server);
        state = RallyState.AwaitingServe;
    }

    private void LaunchServe()
    {
        Vector3 origin = activeServer.FreeHandBallPosition(radius);
        Vector3 destination = receivingBlade.bounds.center;
        if (queuedServeLane.HasValue)
            destination.z = queuedServeLane.Value;
        CancelQueuedServe();

        body.position = origin;
        body.isKinematic = false;
        body.collisionDetectionMode = rallyCollisionMode;
        body.interpolation = rallyInterpolation;
        sphere.enabled = true;
        body.angularVelocity = Vector3.zero;
        body.linearVelocity = ServeVelocity(origin, destination);
        body.WakeUp();

        activeServer.SetHoldingBall(false);
        state = RallyState.InRally;
        referee.BeginServe();
        SetRallyActive(true);
    }

    private void SetRallyActive(bool active)
    {
        playerOne.SetRallyActive(active);
        playerTwo.SetRallyActive(active);
    }

    private void ClampSpin()
    {
        Vector3 spin = body.angularVelocity;
        if (!body.isKinematic && spin.sqrMagnitude > maxSpinRate * maxSpinRate)
            body.angularVelocity = Vector3.ClampMagnitude(spin, maxSpinRate);
    }

    private void OnCollisionStay(Collision collision) => ClampSpin();

    private void OnCollisionEnter(Collision collision)
    {
        ClampSpin();

        if (state != RallyState.InRally)
            return;

        if (collision.collider == floor)
        {
            referee.ReportTerminal(RallyRules.PointReason.FloorContact);
            return;
        }

        if (collision.collider == net)
        {
            referee.ReportNet();
            if (netSoundStep != fixedStep && incomingVelocity.sqrMagnitude > 0.25f)
            {
                netSoundStep = fixedStep;
                ContactSound?.Invoke(ContactCue.Net, collision.GetContact(0).point, 0.38f);
            }
            return;
        }

        if (collision.collider == tableHalf || collision.collider == otherTableHalf)
        {
            if (lastTableStep != fixedStep)
            {
                lastTableStep = fixedStep;
                var contact = collision.GetContact(0);
                if (contact.normal.y > 0.1f && contact.point.y >= collision.collider.bounds.max.y - 0.003f)
                    referee.ReportBounce(collision.collider);
                else
                    referee.ReportTerminal(RallyRules.PointReason.OutOfBounds);
            }

            if (state == RallyState.InRally && bounceSoundStep != fixedStep && incomingVelocity.y < -1f
                && collision.GetContact(0).normal.y > 0.7f && body.linearVelocity.y > 0.2f)
            {
                bounceSoundStep = fixedStep;
                ContactSound?.Invoke(ContactCue.Table, collision.GetContact(0).point,
                    Mathf.Lerp(0.22f, 0.44f, Mathf.InverseLerp(1.5f, 4.5f, -incomingVelocity.y)));
            }
            return;
        }

        if (hitStep == fixedStep || !collision.rigidbody)
            return;

        var paddle = collision.rigidbody.GetComponent<PlayerPaddle>();
        if (paddle != playerOne && paddle != playerTwo)
            return;

        if (paddle == lastPaddle && Time.fixedTime - lastHitTime < 0.09f)
            return;

        Collider blade = paddle == playerOne ? bladeOne : bladeTwo;
        Collider otherBlade = paddle == playerOne ? bladeTwo : bladeOne;
        float intoCourt = Mathf.Sign(otherBlade.bounds.center.x - blade.bounds.center.x);
        if (incomingVelocity.x * intoCourt > -0.3f)
            return;

        if (collision.collider != blade)
            return;

        Vector3 impact = collision.GetContact(0).point;
        if (impact.y < blade.bounds.min.y - radius)
            return;

        RallyRules.Player hitter = paddle == playerOne ? RallyRules.Player.Player1 : RallyRules.Player.Player2;
        if (!referee.ReportRacket(hitter))
            return;

        float width = Mathf.Max(0.05f, blade.bounds.extents.z);
        float edge = Mathf.Clamp((impact.z - blade.bounds.center.z) / width, -1f, 1f);
        float height = Mathf.Clamp((impact.y - blade.bounds.center.y) / blade.bounds.extents.y, -1f, 1f);
        float sweep = paddle.LaneVelocityZ;
        // Reserve lateral steering for edge hits and player input, not the animated follow-through.
        float edgeCut = Mathf.Sign(edge) * Mathf.InverseLerp(0.35f, 1f, Mathf.Abs(edge)) * 0.045f;
        Bounds table = tableHalf.bounds;
        Vector3 target = otherBlade.bounds.center;
        float lane = Mathf.Lerp(paddle.BladeLaneZ, body.position.z, 0.25f);
        target.z = Mathf.Clamp(lane + edgeCut + sweep * 0.065f,
            table.min.z + 0.09f, table.max.z - 0.09f);

        bool smash = paddle.IsSmash;
        bool lob = !smash && height < -0.58f && Mathf.Abs(sweep) > 1.2f;
        float speed = Mathf.Clamp(4.95f + (Mathf.Abs(incomingVelocity.x) - 4.95f) * 0.18f
            + Mathf.Abs(sweep) * 0.21f + height * 0.29f + paddle.CurrentVelocity.x * intoCourt * 0.20f, 4.55f, 5.85f);
        target.x -= intoCourt * 0.11f;
        target.y += 0.024f;
        if (smash)
            speed = Mathf.Clamp(speed + 1.10f, 5.65f, 7.0f);
        if (lob)
        {
            speed = 2.65f;
            target.y += 0.41f;
        }
        // Replace the solver's post-contact velocity once; stacking an impulse would add its rebound twice.
        // CCD can report contact before the sphere reaches the surface, so start from the actual contact pose.
        body.linearVelocity = ReturnVelocity(body.position, target, speed);
        body.angularVelocity = StrikeSpin(paddle, blade, impact, intoCourt);
        lastPaddle = paddle;
        lastHitTime = Time.fixedTime;
        hitStep = fixedStep;
        paddle.NotifyReturn(impact);
        ContactSound?.Invoke(ContactCue.Racket, impact, Mathf.Lerp(0.36f, 0.66f, Mathf.InverseLerp(4.5f, 7f, speed)));
    }

    private Vector3 StrikeSpin(PlayerPaddle paddle, Collider blade, Vector3 impact, float intoCourt)
    {
        Vector3 face = blade.transform.forward;
        if (face.x * intoCourt < 0f)
            face = -face;

        // A quiet angled block should retain less spin than an active brush.
        Vector3 courtNormal = Vector3.right * intoCourt;
        Vector3 contactSlip = Vector3.ProjectOnPlane(paddle.BladePointVelocity(impact) - incomingVelocity * 0.24f, courtNormal);
        Vector3 offset = Vector3.ProjectOnPlane(impact - blade.bounds.center, face);
        Vector3 brush = contactSlip + offset * 2.5f;
        Vector3 generated = Vector3.Cross(-face, brush) * (0.55f / radius);
        return Vector3.ClampMagnitude(incomingSpin * 0.25f + generated, maxSpinRate);
    }

    private Vector3 ServeVelocity(Vector3 origin, Vector3 target)
    {
        Bounds own = (server == RallyRules.Player.Player1 ? tableHalf : otherTableHalf).bounds;
        Bounds receiving = (server == RallyRules.Player.Player1 ? otherTableHalf : tableHalf).bounds;
        float gravity = -Physics.gravity.y;
        float surface = own.max.y + radius;
        float direction = Mathf.Sign(target.x - origin.x);
        float strikeX = target.x - direction * 0.13f;
        float netX = net.bounds.center.x;
        float error = float.PositiveInfinity;
        Vector3 best = new Vector3(direction * 3.65f, -0.5f, 0f);

        // Pick the launch once; the two bounces and any net contact remain physical.
        for (int i = 0; i <= 22; i++)
        {
            float first = Mathf.Lerp(0.125f, 0.29f, i / 22f);
            float lift = (surface - origin.y) / first + 0.5f * gravity * first;
            float rebound = (gravity * first - lift) * restitution;
            float betweenBounces = 2f * rebound / gravity;
            for (int j = 0; j <= 24; j++)
            {
                float speed = Mathf.Lerp(3.1f, 4.35f, j / 24f);
                float xFirst = origin.x + first * direction * speed;
                float rollingSpeed = speed * 0.92f;
                float xSecond = xFirst + betweenBounces * direction * rollingSpeed;
                if (xFirst < own.min.x + 0.13f || xFirst > own.max.x - 0.13f
                    || xSecond < receiving.min.x + 0.14f || xSecond > receiving.max.x - 0.14f)
                    continue;

                float toNet = Mathf.Abs(netX - xFirst) / rollingSpeed;
                float clearance = surface + rebound * toNet - 0.5f * gravity * toNet * toNet
                    - net.bounds.max.y - radius;
                if (clearance < 0.045f)
                    continue;

                float after = Mathf.Abs(strikeX - xSecond) / rollingSpeed;
                float y = surface + rebound * restitution * after - 0.5f * gravity * after * after;
                float cost = Mathf.Abs(y - target.y) + 0.10f * Mathf.Abs(speed - 3.75f);
                if (cost >= error)
                    continue;

                error = cost;
                float total = first + betweenBounces + after;
                best = new Vector3(direction * speed, lift + 0.5f * gravity * Time.fixedDeltaTime,
                    (target.z - origin.z) / total);
            }
        }

        return best;
    }

    private Vector3 ReturnVelocity(Vector3 origin, Vector3 target, float forwardSpeed)
    {
        Bounds table = tableHalf.bounds;
        Bounds netBounds = net.bounds;
        float gravity = -Physics.gravity.y;
        float surface = table.max.y + radius;
        float endTime = Mathf.Abs(target.x - origin.x) / forwardSpeed;
        float netTime = Mathf.Abs(netBounds.center.x - origin.x) / forwardSpeed;
        float vx = (target.x - origin.x) / endTime;
        float vz = Mathf.Clamp((target.z - origin.z) / endTime, -2.5f, 2.5f);
        float outerEdge = netBounds.center.x + Mathf.Sign(vx) * table.size.x;
        float bestError = float.PositiveInfinity;
        float vertical = Mathf.Max(0.5f,
            (netBounds.max.y + radius + 0.044f - origin.y) / netTime + 0.5f * gravity * netTime);

        // Fit a single table bounce on the receiving half, with clearance at the net.
        // Unity's collider and PhysicsMaterial still determine the actual rebound.
        for (int i = 0; i <= 24; i++)
        {
            float t = endTime * Mathf.Lerp(0.55f, 0.92f, i / 24f);
            float landingX = origin.x + vx * t;
            if (Mathf.Abs(landingX - netBounds.center.x) < 0.11f
                || (outerEdge - landingX) * Mathf.Sign(vx) < 0.07f)
                continue;

            float vy = (surface - origin.y) / t + 0.5f * gravity * t;
            float netHeight = origin.y + vy * netTime - 0.5f * gravity * netTime * netTime;
            if (netHeight < netBounds.max.y + radius + 0.032f)
                continue;

            float travelAfterBounce = endTime - t;
            float reboundSpeed = (gravity * t - vy) * restitution;
            float arrivalHeight = surface + reboundSpeed * travelAfterBounce - 0.5f * gravity * travelAfterBounce * travelAfterBounce;
            float preferredClearance = 0.12f;
            float clearance = netHeight - netBounds.max.y - radius;
            float error = Mathf.Abs(arrivalHeight - target.y)
                + Mathf.Max(0f, preferredClearance - clearance) * 0.22f;
            if (error < bestError)
            {
                bestError = error;
                vertical = vy;
            }
        }

        // PhysX integrates gravity before moving the sphere each step.
        return new Vector3(vx, vertical + 0.5f * gravity * Time.fixedDeltaTime, vz);
    }
}
