using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(55)]
[DisallowMultipleComponent]
public sealed class ServeController : MonoBehaviour
{
    [SerializeField] private PingPongBall ball;
    [SerializeField] private AIPaddle computer;

    private InputAction serve;
    private bool inputSuspended;

    internal RallyRules.Player OpeningServer => ball.OpeningServer;

    private bool ComputerServing => computer && computer.IsComputerControlled
        && ball.CurrentServer == RallyRules.Player.Player2;

    internal bool IsComputerServeReady => ball && ball.IsReadyForServe && ComputerServing;

    private void Awake()
    {
        if (!(InspectorReferences.Require(this, ball, nameof(ball))
            & InspectorReferences.Require(this, computer, nameof(computer))))
        {
            enabled = false;
            return;
        }

        serve = new InputAction(binding: "<Keyboard>/space", type: InputActionType.Button);
        serve.performed += OnServe;
    }

    private void OnEnable() => serve.Enable();

    private void OnDisable()
    {
        serve?.Disable();
        if (ball)
            ball.CancelQueuedServe();
    }

    private void OnDestroy() => serve?.Dispose();

    private void OnServe(InputAction.CallbackContext context)
    {
        if (!inputSuspended && ball && ball.IsReadyForServe && !ComputerServing)
            ball.QueueServe();
    }

    internal void QueueComputerServe(float lane)
    {
        if (IsComputerServeReady)
            ball.QueueServe(lane);
    }

    internal void SetServeInputSuspended(bool suspended)
    {
        inputSuspended = suspended;
        if (suspended)
            ball.CancelQueuedServe();
    }

    internal void SetNextServer(RallyRules.Player server) => ball.SetNextServer(server);
    internal void RestartMatch(RallyRules.Player server) => ball.RestartMatch(server);
    internal void StopMatch() => ball.StopMatch();
}
