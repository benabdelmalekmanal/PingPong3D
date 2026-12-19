using System;

public sealed class RallyRules
{
    public enum GameState { Serve, InPlay, PointOver }
    public enum Player { Player1, Player2 }
    public enum PointReason
    {
        ServiceWrongFirstBounce, ServiceWrongSecondBounce, ServiceIncomplete, ServiceNetFault,
        ReturnWrongSide, ReturnNetFault, DoubleBounce, Obstruction, MissedReturn,
        OutOfBounds, FloorContact, BallStopped
    }

    public GameState State { get; private set; } = GameState.Serve;
    public ulong RallyNumber { get; private set; }
    public Player Server { get; private set; }
    public Player? LastHitter { get; private set; }
    public Player? LastBounce { get; private set; }
    public int BounceCount { get; private set; }
    public event Action<Player, PointReason> PointAwarded;
    public event Action ServiceLet;
    internal event Action RallyEnded;

    internal bool IsLive => live;

    private bool live, netTouched, serviceShot;
    private Player Hitter => LastHitter.Value;
    internal Player Receiver => Opponent(Hitter);

    internal void PrepareServe(Player server)
    {
        Server = server;
        State = GameState.Serve;
        LastHitter = null;
        LastBounce = null;
        BounceCount = 0;
        netTouched = false;
        serviceShot = true;
        live = false;
    }

    internal void BeginServe()
    {
        if (State != GameState.Serve || live)
            return;
        LastHitter = Server;
        RallyNumber++;
        live = true;
    }

    internal void ReportNet()
    {
        if (live)
            netTouched = true;
    }

    internal void ReportBounce(Player side)
    {
        if (!live)
            return;

        LastBounce = side;
        BounceCount++;

        if (State == GameState.Serve)
        {
            if (BounceCount == 1)
            {
                if (side != Server)
                    Award(Receiver, PointReason.ServiceWrongFirstBounce);
                return;
            }

            if (side == Server)
                Award(Receiver, netTouched ? PointReason.ServiceNetFault : PointReason.ServiceWrongSecondBounce);
            else if (netTouched)
                Let();
            else
                State = GameState.InPlay;
            return;
        }

        if (BounceCount > RequiredBounces)
            Award(Hitter, side == Receiver ? PointReason.DoubleBounce : PointReason.MissedReturn);
        else if (side != Receiver)
            Award(Receiver, netTouched ? PointReason.ReturnNetFault : PointReason.ReturnWrongSide);

    }

    internal bool ReportRacket(Player player)
    {
        if (!live)
            return false;

        if (player != Receiver)
        {
            // The physics layer suppresses same-stroke racket contacts. A later strike
            // from the same end still cannot replace the required opponent's return.
            return false;
        }

        if (!HasLanded)
        {
            if (State == GameState.Serve && netTouched)
                Let();
            else
                Award(Hitter, PointReason.Obstruction);
            return false;
        }

        serviceShot = false;
        LastHitter = player;
        LastBounce = null;
        BounceCount = 0;
        netTouched = false;
        return true;
    }

    internal void ReportTerminal(PointReason reason)
    {
        if (!live)
            return;

        if (HasLanded)
            Award(Hitter, PointReason.MissedReturn);
        else if (State == GameState.Serve)
            Award(Receiver, netTouched ? PointReason.ServiceNetFault : PointReason.ServiceIncomplete);
        else
            Award(Receiver, netTouched ? PointReason.ReturnNetFault : reason);
    }

    private int RequiredBounces => serviceShot ? 2 : 1;
    internal bool HasLanded => State == GameState.InPlay && BounceCount >= RequiredBounces
        && LastBounce == Receiver;

    private void Award(Player winner, PointReason reason)
    {
        Finish();
        PointAwarded?.Invoke(winner, reason);
    }

    private void Let()
    {
        Finish();
        ServiceLet?.Invoke();
    }

    private void Finish()
    {
        live = false;
        State = GameState.PointOver;
        RallyEnded?.Invoke();
    }

    private static Player Opponent(Player player) => player == Player.Player1 ? Player.Player2 : Player.Player1;
}
