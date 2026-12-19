using System;
using UnityEngine;
using Player = RallyRules.Player;
using PointReason = RallyRules.PointReason;

[DisallowMultipleComponent]
public sealed class Referee : MonoBehaviour
{
    [SerializeField] private BoxCollider sideA;
    [SerializeField] private BoxCollider sideB;

    private readonly RallyRules rules = new RallyRules();

    public RallyRules.GameState State => rules.State;
    public ulong RallyNumber => rules.RallyNumber;
    public Player Server => rules.Server;
    public Player? LastHitter => rules.LastHitter;
    public Player? LastBounce => rules.LastBounce;
    public int BounceCount => rules.BounceCount;
    public event Action<Player, PointReason> PointAwarded
    {
        add => rules.PointAwarded += value;
        remove => rules.PointAwarded -= value;
    }
    public event Action ServiceLet
    {
        add => rules.ServiceLet += value;
        remove => rules.ServiceLet -= value;
    }
    internal event Action RallyEnded
    {
        add => rules.RallyEnded += value;
        remove => rules.RallyEnded -= value;
    }

    private void Awake()
    {
        bool valid = InspectorReferences.Require(this, sideA, nameof(sideA))
            & InspectorReferences.Require(this, sideB, nameof(sideB));
        if (sideA && sideA.tag != "SideA")
        {
            Debug.LogError($"{name}.{nameof(sideA)} must have the SideA tag.", this);
            valid = false;
        }
        if (sideB && sideB.tag != "SideB")
        {
            Debug.LogError($"{name}.{nameof(sideB)} must have the SideB tag.", this);
            valid = false;
        }
        if (!valid)
            enabled = false;
    }

    internal bool HasTableHalves(BoxCollider one, BoxCollider two) => sideA == one && sideB == two;
    internal void PrepareServe(Player server) => rules.PrepareServe(server);
    internal void BeginServe() => rules.BeginServe();
    internal void ReportNet() => rules.ReportNet();
    internal bool ReportRacket(Player player) => rules.ReportRacket(player);
    internal void ReportTerminal(PointReason reason) => rules.ReportTerminal(reason);

    internal void ReportBounce(Collider surface)
    {
        if (surface == sideA)
            rules.ReportBounce(Player.Player1);
        else if (surface == sideB)
            rules.ReportBounce(Player.Player2);
    }

    internal void CheckEndLine(Vector3 center, Vector3 velocity, float radius)
    {
        if (!rules.IsLive || rules.HasLanded)
            return;
        Bounds court = (rules.Receiver == Player.Player1 ? sideA : sideB).bounds;
        bool beyond = rules.Receiver == Player.Player1
            ? center.x + radius < court.min.x && velocity.x < 0f
            : center.x - radius > court.max.x && velocity.x > 0f;
        if (beyond)
            ReportTerminal(PointReason.OutOfBounds);
    }
}
