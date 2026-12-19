using Player = RallyRules.Player;

public sealed class MatchRules
{
    private readonly Player openingServer;
    private ulong lastScoredRally;

    public MatchRules(Player openingServer)
    {
        this.openingServer = openingServer;
        Restart();
    }

    public int PlayerOneScore { get; private set; }
    public int PlayerTwoScore { get; private set; }
    public Player CurrentServer { get; private set; }
    public Player? Winner { get; private set; }
    public Player? MatchPoint
    {
        get
        {
            if (Winner.HasValue)
                return null;
            if (HasWon(PlayerOneScore + 1, PlayerTwoScore))
                return Player.Player1;
            if (HasWon(PlayerTwoScore + 1, PlayerOneScore))
                return Player.Player2;
            return null;
        }
    }

    internal void Restart()
    {
        PlayerOneScore = 0;
        PlayerTwoScore = 0;
        Winner = null;
        CurrentServer = openingServer;
    }

    internal bool ApplyPoint(Player winner, ulong rally)
    {
        if (Winner.HasValue || rally <= lastScoredRally)
            return false;
        lastScoredRally = rally;

        if (winner == Player.Player1)
            PlayerOneScore++;
        else
            PlayerTwoScore++;

        if (HasWon(PlayerOneScore, PlayerTwoScore) || HasWon(PlayerTwoScore, PlayerOneScore))
            Winner = winner;
        else
        {
            int totalPoints = PlayerOneScore + PlayerTwoScore;
            int rotations = totalPoints < 20 ? totalPoints / 2 : totalPoints - 10;
            Player opponent = openingServer == Player.Player1 ? Player.Player2 : Player.Player1;
            CurrentServer = rotations % 2 == 0 ? openingServer : opponent;
        }

        return true;
    }

    private static bool HasWon(int score, int opponentScore) => score >= 11 && score - opponentScore >= 2;
}
