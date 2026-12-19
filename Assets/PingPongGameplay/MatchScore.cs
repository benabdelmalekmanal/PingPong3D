using System;
using UnityEngine;
using Player = RallyRules.Player;

[DefaultExecutionOrder(60)]
[DisallowMultipleComponent]
public sealed class MatchScore : MonoBehaviour
{
    [SerializeField] private Referee referee;
    [SerializeField] private ServeController serveController;

    private MatchRules rules;
    public int PlayerOneScore => rules?.PlayerOneScore ?? 0;
    public int PlayerTwoScore => rules?.PlayerTwoScore ?? 0;
    public Player CurrentServer => rules?.CurrentServer ?? Player.Player1;
    public Player? Winner => rules?.Winner;
    public Player? MatchPoint => rules?.MatchPoint;

    public event Action Changed;

    private void Awake()
    {
        if (!(InspectorReferences.Require(this, referee, nameof(referee))
            & InspectorReferences.Require(this, serveController, nameof(serveController))))
        {
            enabled = false;
            return;
        }

        rules = new MatchRules(serveController.OpeningServer);
    }

    private void OnEnable() => referee.PointAwarded += OnPointAwarded;

    private void OnDisable()
    {
        if (referee)
            referee.PointAwarded -= OnPointAwarded;
    }

    private void Start() => Changed?.Invoke();

    public void RestartMatch()
    {
        rules.Restart();
        serveController.RestartMatch(CurrentServer);
        Changed?.Invoke();
    }

    private void OnPointAwarded(Player winner, RallyRules.PointReason reason)
    {
        if (referee.State != RallyRules.GameState.PointOver || !rules.ApplyPoint(winner, referee.RallyNumber))
            return;

        if (Winner.HasValue)
            serveController.StopMatch();
        else
            serveController.SetNextServer(CurrentServer);

        Changed?.Invoke();
    }
}
