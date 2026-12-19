using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerPaddle))]
public sealed class AIPaddle : MonoBehaviour
{
    public enum GameMode { PlayerVsComputer, PlayerVsPlayer }
    public enum Difficulty { Easy, Medium, Hard }

    [System.Serializable]
    private struct Profile
    {
        [Min(0f)] public float movementSpeed;
        [Min(0f)] public float reactionTime;
        [Min(0f)] public float predictionError;

        public Profile(float movementSpeed, float reactionTime, float predictionError)
        {
            this.movementSpeed = movementSpeed;
            this.reactionTime = reactionTime;
            this.predictionError = predictionError;
        }
    }

    [SerializeField] private PingPongBall ball;
    [SerializeField] private ServeController serveController;
    [SerializeField] private GameMode mode = GameMode.PlayerVsComputer;
    [SerializeField] private Difficulty difficulty = Difficulty.Medium;
    [SerializeField] private Profile easy = new Profile(1.30f, 0.32f, 0.12f);
    [SerializeField] private Profile medium = new Profile(1.90f, 0.17f, 0.043f);
    [SerializeField] private Profile hard = new Profile(2.25f, 0.085f, 0.016f);

    public GameMode Mode => mode;
    public Difficulty Level => difficulty;
    public event System.Action ConfigurationChanged;
    internal bool IsComputerControlled => isActiveAndEnabled && ball && mode == GameMode.PlayerVsComputer;

    private bool tracking, hasPrediction;
    private float nextPrediction, serveWait, laneError, intercept;
    private Profile Settings => difficulty == Difficulty.Easy ? easy : difficulty == Difficulty.Hard ? hard : medium;

    // A menu can select a mode and difficulty, then start a fresh match with MatchScore.
    private void Awake()
    {
        if (!(InspectorReferences.Require(this, ball, nameof(ball))
            & InspectorReferences.Require(this, serveController, nameof(serveController))))
        {
            enabled = false;
            return;
        }
    }

    public void Configure(GameMode gameMode, Difficulty level)
    {
        mode = gameMode;
        difficulty = level;
        ResetPlanning();
        ConfigurationChanged?.Invoke();
    }

    internal void ResetPlanning()
    {
        tracking = hasPrediction = false;
        nextPrediction = serveWait = 0f;
    }

    internal float ReadMovement(float lane, float contactX, float forwardX, float playerSpeed, float dt)
    {
        Bounds table = ball.TableBounds;
        var profile = Settings;
        if (serveController && serveController.IsComputerServeReady)
        {
            serveWait += dt;
            if (serveWait >= 0.52f + profile.reactionTime)
            {
                float spread = difficulty == Difficulty.Easy ? 0.16f : difficulty == Difficulty.Hard ? 0.44f : 0.33f;
                serveController.QueueComputerServe(table.center.z + Random.Range(-spread, spread));
            }
        }
        else
        {
            serveWait = 0f;
        }

        var body = ball.Body;
        Vector3 velocity = body.linearVelocity;
        bool incoming = ball.IsRallyLive && velocity.x * forwardX < -0.5f
            && (contactX - body.position.x) * velocity.x > 0f;
        if (!incoming)
        {
            tracking = hasPrediction = false;
            return MoveToward(lane, table.center.z, profile.movementSpeed * 0.65f, playerSpeed, dt);
        }

        if (!tracking)
        {
            tracking = true;
            nextPrediction = profile.reactionTime;
            // Sample once per incoming shot so replanning does not make the racket jitter.
            laneError = Random.Range(-1f, 1f) * profile.predictionError * (0.55f + velocity.magnitude / 5f);
        }

        nextPrediction -= dt;
        if (nextPrediction <= 0f)
        {
            hasPrediction = TryPredictIntercept(body.position, velocity, body.angularVelocity, contactX, table,
                ball, out intercept);
            nextPrediction = Mathf.Max(0.045f, profile.reactionTime * 0.42f);
        }

        return hasPrediction ? MoveToward(lane, intercept + laneError, profile.movementSpeed, playerSpeed, dt) : 0f;
    }

    internal static bool TryPredictIntercept(Vector3 position, Vector3 velocity, Vector3 spin, float contactX,
        Bounds table, PingPongBall flight, out float lane)
    {
        const float dt = 0.01f;
        float radius = flight.BallRadius;
        float restitution = flight.TableRestitution;
        float surface = table.max.y + radius;
        float spinDamping = 1f / (1f + flight.Body.angularDamping * dt);
        lane = position.z;
        if ((contactX - position.x) * velocity.x <= 0f)
            return false;

        for (int step = 0; step < 170; step++)
        {
            Vector3 previous = position;
            velocity += (Physics.gravity + flight.EstimateMagnusAcceleration(spin, velocity)) * dt;
            spin *= spinDamping;
            position += velocity * dt;
            if (previous.y >= surface && position.y < surface && velocity.y < 0f
                && position.x >= table.min.x && position.x <= table.max.x
                && position.z >= table.min.z && position.z <= table.max.z)
            {
                position.y = surface + (surface - position.y) * restitution;
                velocity.y *= -restitution;
                velocity.x *= 0.96f;
                velocity.z *= 0.96f;
                spin *= 0.78f;
            }

            if ((contactX - previous.x) * (contactX - position.x) <= 0f)
            {
                float fraction = Mathf.InverseLerp(previous.x, position.x, contactX);
                float height = Mathf.Lerp(previous.y, position.y, fraction);
                lane = Mathf.Lerp(previous.z, position.z, fraction);
                return height >= table.max.y + 0.10f && height <= table.max.y + 0.91f
                    && lane >= table.min.z - radius && lane <= table.max.z + radius;
            }

            if (position.y < table.min.y - 0.1f)
                break;
        }

        return false;
    }

    private static float MoveToward(float lane, float goal, float cap, float fullSpeed, float dt)
    {
        if (fullSpeed <= 0f || dt <= 0f || Mathf.Abs(goal - lane) < 0.016f)
            return 0f;
        float velocity = Mathf.Clamp((goal - lane) / dt, -cap, cap);
        return Mathf.Clamp(velocity / fullSpeed, -1f, 1f);
    }
}
