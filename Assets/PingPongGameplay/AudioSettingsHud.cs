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
    }

    private void OnEnable()
    {
        master.SetValueWithoutNotify(audioManager.MasterVolume);
        effects.SetValueWithoutNotify(audioManager.EffectsVolume);
        music.SetValueWithoutNotify(audioManager.MusicVolume);
        musicEnabled.SetIsOnWithoutNotify(audioManager.MusicEnabled);
        audioButton.onClick.AddListener(TogglePanel);
        master.onValueChanged.AddListener(audioManager.SetMasterVolume);
        effects.onValueChanged.AddListener(audioManager.SetEffectsVolume);
        music.onValueChanged.AddListener(audioManager.SetMusicVolume);
        musicEnabled.onValueChanged.AddListener(audioManager.SetMusicEnabled);
    }

    private void OnDisable()
    {
        audioButton.onClick.RemoveListener(TogglePanel);
        master.onValueChanged.RemoveListener(audioManager.SetMasterVolume);
        effects.onValueChanged.RemoveListener(audioManager.SetEffectsVolume);
        music.onValueChanged.RemoveListener(audioManager.SetMusicVolume);
        musicEnabled.onValueChanged.RemoveListener(audioManager.SetMusicEnabled);
    }

    public void ShowSettings()
    {
        settingsPanel.SetActive(true);
        BringToFront();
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
