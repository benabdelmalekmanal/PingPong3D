using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class AudioSettingsHud : MonoBehaviour
{
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private Button audioButton;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider master;
    [SerializeField] private Slider effects;
    [SerializeField] private Slider music;
    [SerializeField] private Toggle musicEnabled;
    private MusicSettings player;

    private void Awake()
    {
        if (!(InspectorReferences.Require(this, audioManager, nameof(audioManager))
            & InspectorReferences.Require(this, audioButton, nameof(audioButton))
            & InspectorReferences.Require(this, settingsPanel, nameof(settingsPanel))
            & InspectorReferences.Require(this, master, nameof(master))
            & InspectorReferences.Require(this, effects, nameof(effects))
            & InspectorReferences.Require(this, music, nameof(music))
            & InspectorReferences.Require(this, musicEnabled, nameof(musicEnabled))))
        {
            enabled = false;
            return;
        }

        var root = new GameObject("Music Settings", typeof(RectTransform));
        var rect = (RectTransform)root.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        player = root.AddComponent<MusicSettings>();
        player.Initialize(audioManager, ToggleMusic);
    }

    private void SyncSettings()
    {
        master.SetValueWithoutNotify(audioManager.MasterVolume);
        effects.SetValueWithoutNotify(audioManager.EffectsVolume);
        music.SetValueWithoutNotify(audioManager.MusicVolume);
        musicEnabled.SetIsOnWithoutNotify(audioManager.MusicEnabled);
    }

    private void OnEnable()
    {
        SyncSettings();
        audioManager.SettingsChanged += SyncSettings;
        audioButton.onClick.AddListener(TogglePanel);
        master.onValueChanged.AddListener(audioManager.SetMasterVolume);
        effects.onValueChanged.AddListener(audioManager.SetEffectsVolume);
        music.onValueChanged.AddListener(audioManager.SetMusicVolume);
        musicEnabled.onValueChanged.AddListener(audioManager.SetMusicEnabled);
    }

    private void OnDisable()
    {
        if (audioManager) audioManager.SettingsChanged -= SyncSettings;
        audioButton.onClick.RemoveListener(TogglePanel);
        master.onValueChanged.RemoveListener(audioManager.SetMasterVolume);
        effects.onValueChanged.RemoveListener(audioManager.SetEffectsVolume);
        music.onValueChanged.RemoveListener(audioManager.SetMusicVolume);
        musicEnabled.onValueChanged.RemoveListener(audioManager.SetMusicEnabled);
    }

    public void ShowSettings()
    {
        if (player.IsOpen) player.Show(false);
        settingsPanel.SetActive(true);
        BringToFront();
    }

    public void ToggleMusic()
    {
        CloseSettings();
        player.Show(!player.IsOpen);
    }

    public bool HandleBack()
    {
        if (player.Back()) return true;
        if (!settingsPanel.activeSelf) return false;
        CloseSettings();
        return true;
    }

    public void OnScreenChanged(GameFlow.ScreenState state)
    {
        CloseSettings();
        if (player.IsOpen) player.Show(false);
        player.gameObject.SetActive(state is GameFlow.ScreenState.Menu
            or GameFlow.ScreenState.Playing or GameFlow.ScreenState.Paused);
    }

    public void CloseSettings()
    {
        if (!settingsPanel.activeSelf)
            return;
        settingsPanel.SetActive(false);
        PlayerPrefs.Save();
    }

    public void BringToFront()
    {
        player.transform.SetAsLastSibling();
        audioButton.transform.SetAsLastSibling();
        settingsPanel.transform.SetAsLastSibling();
    }

    private void TogglePanel()
    {
        if (settingsPanel.activeSelf)
            CloseSettings();
        else
            ShowSettings();
    }
}
