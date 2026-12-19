using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MatchScoreHud : MonoBehaviour
{
    [SerializeField] private MatchScore match;
    [SerializeField] private AIPaddle computer;
    [SerializeField] private TMP_Text modeLabel;
    [SerializeField] private TMP_Text playerOneScore;
    [SerializeField] private TMP_Text playerTwoScore;
    [SerializeField] private TMP_Text serverLabel;
    [SerializeField] private TMP_Text matchPointLabel;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text winnerLabel;
    [SerializeField] private TMP_Text resultScore;
    [SerializeField] private Button restartButton;

    private static readonly Color Blue = new Color32(112, 210, 255, 255);
    private static readonly Color Red = new Color32(255, 137, 150, 255);

    private GameFlow flow;
    private TMP_Text playerOneName, playerTwoName;

    private void Awake()
    {
        if (!(InspectorReferences.Require(this, match, nameof(match))
            & InspectorReferences.Require(this, computer, nameof(computer))
            & InspectorReferences.Require(this, modeLabel, nameof(modeLabel))
            & InspectorReferences.Require(this, playerOneScore, nameof(playerOneScore))
            & InspectorReferences.Require(this, playerTwoScore, nameof(playerTwoScore))
            & InspectorReferences.Require(this, serverLabel, nameof(serverLabel))
            & InspectorReferences.Require(this, matchPointLabel, nameof(matchPointLabel))
            & InspectorReferences.Require(this, resultPanel, nameof(resultPanel))
            & InspectorReferences.Require(this, winnerLabel, nameof(winnerLabel))
            & InspectorReferences.Require(this, resultScore, nameof(resultScore))
            & InspectorReferences.Require(this, restartButton, nameof(restartButton))))
        {
            enabled = false;
            return;
        }
    }

    private void OnEnable()
    {
        match.Changed += Refresh;
        computer.ConfigurationChanged += RefreshMode;
        RefreshMode();
        flow = GetComponent<GameFlow>();
        playerOneName = playerOneScore.transform.parent.Find("Player 1 name")?.GetComponent<TMP_Text>();
        playerTwoName = playerTwoScore.transform.parent.Find("Player 2 name")?.GetComponent<TMP_Text>();
        ConfigureNameLabel(playerOneName, 12, true);
        ConfigureNameLabel(playerTwoName, 12, true);
        ConfigureNameLabel(serverLabel, 12);
        ConfigureNameLabel(matchPointLabel, 12);
        ConfigureNameLabel(winnerLabel, 16);
        ConfigureNameLabel(resultScore, 12);
        restartButton.onClick.AddListener(Restart);
        Refresh();
    }

    private static void ConfigureNameLabel(TMP_Text label, float minimum, bool wrap = false)
    {
        if (!label)
            return;

        label.richText = false;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.fontSizeMax = label.fontSize;
        label.fontSizeMin = minimum;
        label.enableAutoSizing = true;
        label.overflowMode = TextOverflowModes.Ellipsis;
    }

    private string NameOf(RallyRules.Player player) => flow ? flow.PlayerName(player)
        : player == RallyRules.Player.Player1 ? "Player 1"
        : computer.Mode == AIPaddle.GameMode.PlayerVsComputer ? "Computer" : "Player 2";

    private void OnDisable()
    {
        match.Changed -= Refresh;
        computer.ConfigurationChanged -= RefreshMode;
        restartButton.onClick.RemoveListener(Restart);
    }

    private void Restart()
    {
        if (flow)
            flow.StartMatch();
        else
            match.RestartMatch();
    }

    private void RefreshMode()
    {
        modeLabel.text = computer.Mode == AIPaddle.GameMode.PlayerVsComputer
            ? $"PLAYER VS COMPUTER  /  {computer.Level.ToString().ToUpperInvariant()}"
            : "PLAYER VS PLAYER";
    }

    private void Refresh()
    {
        if (playerOneName) playerOneName.text = NameOf(RallyRules.Player.Player1);
        if (playerTwoName) playerTwoName.text = NameOf(RallyRules.Player.Player2);
        playerOneScore.text = match.PlayerOneScore.ToString();
        playerTwoScore.text = match.PlayerTwoScore.ToString();

        var winner = match.Winner;
        var matchPoint = match.MatchPoint;
        serverLabel.gameObject.SetActive(!winner.HasValue);
        serverLabel.text = $"{NameOf(match.CurrentServer)} serves";
        serverLabel.color = match.CurrentServer == RallyRules.Player.Player1 ? Blue : Red;
        matchPointLabel.gameObject.SetActive(matchPoint.HasValue);
        if (matchPoint.HasValue)
            matchPointLabel.text = $"Match Point — {NameOf(matchPoint.Value)}";

        resultPanel.SetActive(winner.HasValue);
        if (winner.HasValue)
        {
            bool playerOneWon = winner.Value == RallyRules.Player.Player1;
            winnerLabel.text = $"{NameOf(winner.Value)} Wins!";
            winnerLabel.color = playerOneWon ? Blue : Red;
            resultScore.text = $"{NameOf(RallyRules.Player.Player1)}  {match.PlayerOneScore}  \u2014  {match.PlayerTwoScore}  {NameOf(RallyRules.Player.Player2)}";
        }
    }
}
