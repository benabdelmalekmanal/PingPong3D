using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(80)]
[DisallowMultipleComponent]
public sealed class GameFlow : MonoBehaviour
{
    public enum ScreenState { Menu, Introduction, Playing, Paused, Results, Setup }

    [SerializeField] private MatchScore match;
    [SerializeField] private ServeController serveController;
    [SerializeField] private AIPaddle computer;
    [SerializeField] private AudioSettingsHud audioSettings;
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private RectTransform scoreboard, modeBadge, victoryPanel;
    [SerializeField] private Button playAgain;

    private static readonly Color Cyan = new Color32(109, 221, 255, 255);
    private static readonly Color Ink = new Color32(6, 18, 32, 246);
    private static readonly Color TextColor = new Color32(235, 248, 255, 255);
    public ScreenState State { get; private set; }
    private AIPaddle.GameMode mode;
    private AIPaddle.Difficulty difficulty;
    private RectTransform overlay, card;
    private CanvasGroup fade;
    private TMP_Text title, caption, countdown;
    private TMP_Text victoryMessage;
    private const int NameLimit = 20;
    private TMP_InputField firstNameInput, secondNameInput;
    private Button startButton;
    private string firstName = "Player 1", secondName = "Player 2";
    private Coroutine sequence;

    public string PlayerName(RallyRules.Player player) => player == RallyRules.Player.Player1 ? firstName : secondName;
    private bool instructions;
    private float entered;

    private void Awake()
    {
        if (!(InspectorReferences.Require(this, match, nameof(match))
            & InspectorReferences.Require(this, serveController, nameof(serveController))
            & InspectorReferences.Require(this, computer, nameof(computer))
            & InspectorReferences.Require(this, audioSettings, nameof(audioSettings))
            & InspectorReferences.Require(this, audioManager, nameof(audioManager))
            & InspectorReferences.Require(this, font, nameof(font))
            & InspectorReferences.Require(this, scoreboard, nameof(scoreboard))
            & InspectorReferences.Require(this, modeBadge, nameof(modeBadge))
            & InspectorReferences.Require(this, victoryPanel, nameof(victoryPanel))
            & InspectorReferences.Require(this, playAgain, nameof(playAgain))))
        {
            enabled = false;
            return;
        }
    }

    private void Start()
    {
        mode = computer.Mode;
        difficulty = computer.Level;
        overlay = Rect("Game Flow", transform, Vector2.one / 2f, Vector2.zero, Vector2.zero);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        var dim = overlay.gameObject.AddComponent<Image>();
        dim.color = new Color(0.015f, 0.045f, 0.08f, 0.45f);
        fade = overlay.gameObject.AddComponent<CanvasGroup>();
        card = Rect("Menu card", overlay, Vector2.one / 2f, Vector2.zero, new Vector2(510, 570));
        card.gameObject.AddComponent<Image>().color = Ink;
        AddResultsActions();
        audioSettings.BringToFront();
        match.Changed += OnMatchChanged;
        ShowMainMenu();
    }

    private void OnDestroy()
    {
        if (match)
            match.Changed -= OnMatchChanged;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard?.mKey.wasPressedThisFrame == true &&
            State is ScreenState.Menu or ScreenState.Playing or ScreenState.Paused)
            audioSettings.ToggleMusic();
        if (keyboard?.escapeKey.wasPressedThisFrame == true && !audioSettings.HandleBack())
        {
            if (State == ScreenState.Playing)
                Pause();
            else if (State == ScreenState.Paused)
                Resume();
            else if (State == ScreenState.Setup || (State == ScreenState.Menu && instructions))
                ShowMainMenu();
        }

        float elapsed = Time.unscaledTime - entered;
        if (overlay && overlay.gameObject.activeSelf)
            fade.alpha = Mathf.Clamp01(elapsed * 7f);
        if (State == ScreenState.Menu && title)
            title.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(elapsed * 2.3f) * 0.025f);
        if (State == ScreenState.Results && victoryPanel)
        {
            victoryPanel.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed * 5f)));
            // Keep the message just below the scoreboard as the panel scales in.
            float bottom = scoreboard.rect.yMin + scoreboard.anchoredPosition.y;
            float y = ((RectTransform)scoreboard.parent).rect.height * .5f + bottom - 19f;
            victoryMessage.rectTransform.anchoredPosition = Vector2.up * (y / victoryPanel.localScale.y);
        }
    }

    public void ShowMainMenu()
    {
        CancelIntroduction();
        SetScreen(ScreenState.Menu, false);
        match.RestartMatch();
        instructions = false;
        ClearCard(570);
        title = Label(card, "PING PONG 3D", 48, 218, Cyan);
        caption = Label(card, "", 19, 162, TextColor);
        Selection();
        ButtonAt(card, "Play", 105, ShowPlayerSetup, true);
        ButtonAt(card, "Change mode", 42, () =>
        {
            mode = mode == AIPaddle.GameMode.PlayerVsComputer ? AIPaddle.GameMode.PlayerVsPlayer : AIPaddle.GameMode.PlayerVsComputer;
            Selection();
        });
        ButtonAt(card, "Change difficulty", -21, () =>
        {
            if (mode == AIPaddle.GameMode.PlayerVsComputer)
                difficulty = (AIPaddle.Difficulty)(((int)difficulty + 1) % 3);
            Selection();
        });
        ButtonAt(card, "How to Play", -84, ShowInstructions);
        ButtonAt(card, "Settings", -147, audioSettings.ShowSettings);
        ButtonAt(card, "Quit", -210, Quit);
        Label(card, "Music: Chillhouse by Frank Schroeter (CC BY 4.0)\ncreativecommons.org/licenses/by/4.0", 13, -257, TextColor);
    }

    private void Selection() => caption.text = ModeText();

    private string ModeText() => mode == AIPaddle.GameMode.PlayerVsComputer
        ? $"PLAYER VS COMPUTER  /  {difficulty.ToString().ToUpperInvariant()}"
        : "PLAYER VS PLAYER";

    private void ShowInstructions()
    {
        instructions = true;
        ClearCard(385);
        Label(card, "HOW TO PLAY", 38, 122, Cyan);
        var rules = Label(card, "Blue moves with W / S\nRed uses Up / Down in two-player mode\nSpace serves when it is your turn\nEscape pauses the match\nFirst to 11 with a two-point lead wins", 20, 12, TextColor);
        rules.rectTransform.sizeDelta = new Vector2(465, 150);
        ButtonAt(card, "Back", -124, ShowMainMenu);
    }

    private void ShowPlayerSetup()
    {
        SetScreen(ScreenState.Setup, false);
        match.RestartMatch();
        ClearCard(440);
        Label(card, "PLAYER SETUP", 38, 168, Cyan);
        Label(card, ModeText(), 18, 128, TextColor);
        firstNameInput = NameField("Player 1 Name", 65, Cyan);
        secondNameInput = null;
        if (mode == AIPaddle.GameMode.PlayerVsPlayer)
            secondNameInput = NameField("Player 2 Name", -32, new Color32(255, 137, 150, 255));
        else
            Label(card, "Opponent · Computer", 22, -35, new Color32(255, 137, 150, 255));

        Label(card, "Up to 20 characters per name", 16, -94, TextColor);
        startButton = ButtonAt(card, "START MATCH", -153, ConfirmNames, true, -99, 205);
        ButtonAt(card, "BACK", -153, ShowMainMenu, false, 119, 164);
        UpdateStartButton();
    }

    private TMP_InputField NameField(string label, float y, Color accent)
    {
        Label(card, label, 20, y + 21, accent);
        var rect = Rect(label + " input", card, Vector2.one / 2f, new Vector2(0, y - 21), new Vector2(374, 47));
        var background = rect.gameObject.AddComponent<Image>();
        background.color = new Color32(20, 45, 68, 255);
        var viewport = Rect("Text area", rect, Vector2.one / 2f, Vector2.zero, new Vector2(346, 42));
        viewport.gameObject.AddComponent<RectMask2D>();
        var value = Label(viewport, "", 23, 0, TextColor);
        value.rectTransform.sizeDelta = viewport.sizeDelta;
        value.alignment = TextAlignmentOptions.MidlineLeft;
        value.richText = false;
        value.textWrappingMode = TextWrappingModes.NoWrap;
        value.overflowMode = TextOverflowModes.Overflow;
        rect.gameObject.SetActive(false);
        var input = rect.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = background;
        input.textViewport = viewport;
        input.textComponent = value;
        input.richText = false;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = NameLimit;
        input.selectionColor = new Color(accent.r, accent.g, accent.b, .35f);
        input.onValueChanged.AddListener(_ => UpdateStartButton());
        rect.gameObject.SetActive(true);
        return input;
    }

    private void UpdateStartButton()
    {
        startButton.interactable = IsValidName(firstNameInput.text)
            && (!secondNameInput || IsValidName(secondNameInput.text));
    }

    private static bool IsValidName(string value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= NameLimit;

    private void ConfirmNames()
    {
        UpdateStartButton();
        if (!startButton.interactable)
            return;

        firstName = firstNameInput.text.Trim();
        secondName = secondNameInput ? secondNameInput.text.Trim() : "Computer";
        StartMatch();
    }

    public void StartMatch()
    {
        CancelIntroduction();
        SetScreen(ScreenState.Introduction, true);
        computer.Configure(mode, difficulty);
        match.RestartMatch();
        ClearCard(295);
        Label(card, ModeText(), 20, 88, Cyan);
        Label(card, $"{firstName}   vs   {secondName}", 21, 47, TextColor);
        countdown = Label(card, "", 68, -34, Cyan);
        sequence = StartCoroutine(Introduce());
    }

    private IEnumerator Introduce()
    {
        for (int n = 3; n >= 0; n--)
        {
            countdown.text = n == 0 ? "GO!" : n.ToString();
            audioManager.PlayCountdown(n);
            float duration = n == 0 ? 0.34f : 0.8f;
            float time = 0f;
            while (time < duration)
            {
                countdown.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.24f, 1f, Mathf.Clamp01(time * 5f));
                yield return null;
                time += Time.unscaledDeltaTime;
            }
        }

        sequence = null;
        SetScreen(ScreenState.Playing, true);
    }

    public void Pause()
    {
        if (State != ScreenState.Playing)
            return;
        SetScreen(ScreenState.Paused, true);
        ClearCard(450);
        Label(card, "MATCH PAUSED", 38, 159, Cyan);
        ButtonAt(card, "Resume", 87, Resume, true);
        ButtonAt(card, "Restart Match", 24, StartMatch);
        ButtonAt(card, "Settings", -39, audioSettings.ShowSettings);
        ButtonAt(card, "Main Menu", -102, ShowMainMenu);
        ButtonAt(card, "Quit", -165, Quit);
    }

    public void Resume()
    {
        if (State == ScreenState.Paused)
            SetScreen(ScreenState.Playing, true);
    }

    private void OnMatchChanged()
    {
        if (match.Winner is RallyRules.Player winner && State == ScreenState.Playing)
        {
            victoryMessage.text = $"CONGRATULATIONS, THE WINNER IS {PlayerName(winner)}!";
            SetScreen(ScreenState.Results, true);
        }
    }

    private void SetScreen(ScreenState state, bool showScore)
    {
        State = state;
        audioManager.SetScreenMusic(state, mode == AIPaddle.GameMode.PlayerVsComputer
            && match.Winner == RallyRules.Player.Player2);
        entered = Time.unscaledTime;
        bool play = state == ScreenState.Playing;
        serveController.SetServeInputSuspended(!play);
        Time.timeScale = play ? 1f : 0f;
        scoreboard.gameObject.SetActive(showScore);
        modeBadge.gameObject.SetActive(showScore);
        overlay.gameObject.SetActive(!play && state != ScreenState.Results);
        audioSettings.OnScreenChanged(state);
    }

    private void CancelIntroduction()
    {
        if (sequence != null)
            StopCoroutine(sequence);
        sequence = null;
    }

    private void ClearCard(float height)
    {
        if (firstNameInput) firstNameInput.DeactivateInputField();
        if (secondNameInput) secondNameInput.DeactivateInputField();
        firstNameInput = secondNameInput = null;
        foreach (Transform child in card)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        card.sizeDelta = new Vector2(510, height);
        Rect("Cyan divider", card, Vector2.one / 2f, new Vector2(0, height / 2f - 2f), new Vector2(510, 3)).gameObject.AddComponent<Image>().color = Cyan;
    }

    private void AddResultsActions()
    {
        victoryPanel.sizeDelta = new Vector2(460, 290);
        Rect("Victory celebration", victoryPanel, Vector2.one / 2f, Vector2.zero, new Vector2(1920, 1080))
            .gameObject.AddComponent<VictoryCelebration>().Bind(match);
        victoryMessage = Label(victoryPanel, "", 24, 0, TextColor);
        victoryMessage.rectTransform.sizeDelta = new Vector2(940, 32);
        victoryMessage.textWrappingMode = TextWrappingModes.NoWrap;
        Label(playAgain.transform, "REMATCH", 20, 0, TextColor);
        playAgain.onClick.AddListener(audioManager.PlayMenuClick);
        var oldLabel = playAgain.transform.Find("Restart label");
        if (oldLabel)
            oldLabel.gameObject.SetActive(false);
        ButtonAt(victoryPanel, "NEW MATCH", -112, ShowPlayerSetup, false, -143, 132);
        ButtonAt(victoryPanel, "MAIN MENU", -112, ShowMainMenu, false, 0, 132);
        ButtonAt(victoryPanel, "Quit", -112, Quit, false, 143, 132);
    }

    private Button ButtonAt(Transform parent, string label, float y, System.Action action, bool primary = false, float x = 0f, float width = 330f)
    {
        var rect = Rect(label, parent, Vector2.one / 2f, new Vector2(x, y), new Vector2(width, 48));
        var image = rect.gameObject.AddComponent<Image>();
        image.color = primary ? new Color32(16, 91, 128, 255) : new Color32(19, 43, 68, 255);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color32(201, 223, 241, 255);
        colors.highlightedColor = Color.white;
        colors.selectedColor = Cyan;
        colors.pressedColor = new Color32(151, 222, 255, 255);
        colors.fadeDuration = 0.14f;
        button.colors = colors;
        Label(rect, label, 21, 0, TextColor);
        button.onClick.AddListener(() => { audioManager.PlayMenuClick(); action(); });
        return button;
    }

    private TMP_Text Label(Transform parent, string text, int size, float y, Color color)
    {
        var t = Rect("Label", parent, Vector2.one / 2f, new Vector2(0, y), new Vector2(450, 56)).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSize = size;
        t.text = text;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.raycastTarget = false;
        t.richText = false;
        t.enableAutoSizing = true;
        t.fontSizeMin = 12;
        t.fontSizeMax = size;
        t.overflowMode = TextOverflowModes.Ellipsis;
        return t;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
