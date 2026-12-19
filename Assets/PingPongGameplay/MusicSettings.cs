using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

[DisallowMultipleComponent]
public sealed class MusicSettings : MonoBehaviour
{
    const string TrackKey = "PingPong.Music.Track";
    const string VolumeKey = "PingPong.Music.Volume";
    const int Rows = 5;
    static readonly Color Navy = new Color32(9, 15, 36, 250);
    static readonly Color Blue = new Color32(31, 50, 85, 255);
    static readonly Color Cyan = new Color32(43, 235, 250, 255);
    static readonly Color Background = new Color32(20, 28, 41, 255);
    static readonly Color Aqua = new Color32(112, 214, 231, 255);
    static readonly Color Slate = new Color32(30, 41, 57, 255);
    static readonly Color Edge = new Color32(64, 82, 104, 255);
    static readonly Color Mist = new Color32(211, 221, 232, 255);
    Sprite rounded, triangle;

    AudioClip[] tracks;
    AudioSource source;
    int selection, page;
    bool paused;
    Font font;
    RectTransform panel, list, launcher, mainMenu, pauseMenu, gameMenu;
    bool started, ownsPause;
    float previousSpeed;
    Text selected, playing, volume, pageNumber;
    readonly Text[] rows = new Text[Rows];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
    }

    static void OnScene(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "PingPongScene" && scene.name != "SampleScene") return;
        if (FindAnyObjectByType<MusicSettings>()) return;
        var root = new GameObject("Music Settings", typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(root, scene);
        root.AddComponent<MusicSettings>();
    }

    void Start()
    {
        var events = FindAnyObjectByType<EventSystem>();
        if (!events) events = new GameObject("EventSystem").AddComponent<EventSystem>();
        if (!events.GetComponent<BaseInputModule>())
            events.gameObject.AddComponent<InputSystemUIInputModule>();

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0;
        source.ignoreListenerPause = true;
        source.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, .5f));
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Build();
        Refresh();
    }

    void Refresh()
    {
        tracks = Resources.LoadAll<AudioClip>("Music");
        Array.Sort(tracks, (a,b) => string.CompareOrdinal(a.name, b.name));
        string saved = PlayerPrefs.GetString(TrackKey);
        selection = Mathf.Max(0, Array.FindIndex(tracks, t => t.name == saved));
        selected.text = tracks.Length == 0 ? "NO MUSIC" : Title(tracks[selection]);
    }

    static string Title(AudioClip track) => track.name switch
    {
        "Akon_-_I_wanna_make_up_right_now_na_na_(mp3.pm)" => "Akon – Right Now",
        "Hello_-_Adele_Anya_May_cover_(mp3.pm) (1)" => "Adele – Hello",
        "Lykke_Li_-_I_Follow_Rivers_The_Magician_Remix_(mp3.pm)" => "Lykke Li – I Follow Rivers",
        "The_Script_-_Hall_of_Fame_Instrumental_(mp3.pm)" => "The Script – Hall of Fame",
        "Wiz_Khalifa_feat._Charlie_Puth_-_See_You_Again_Instrumental_Prod._by_Charlie_Puth_DJ_Frank_E_and_(mp3.pm)" => "Wiz Khalifa – See You Again",
        _ => track.name.Replace('_', ' ')
    };

    void Choose(int index)
    {
        selection = index;
        selected.text = Title(tracks[index]);
        PlayerPrefs.SetString(TrackKey, tracks[index].name);
        if (list.gameObject.activeSelf && EventSystem.current)
            EventSystem.current.SetSelectedGameObject(panel.Find("PLAY").gameObject);
        list.gameObject.SetActive(false);
    }

    void Play(int step)
    {
        if (tracks.Length == 0) return;
        Choose((selection + step + tracks.Length) % tracks.Length);
        source.Stop();
        source.clip = tracks[selection];
        source.Play();
        paused = false;
        playing.text = Title(source.clip);
    }

    void Pause(bool value)
    {
        if (!source.clip || paused == value) return;
        if (value) source.Pause();
        else source.UnPause();
        paused = value;
        playing.text = (paused ? "PAUSED  /  " : "") + Title(source.clip);
    }

    void Stop()
    {
        source.Stop();
        source.clip = null;
        paused = false;
        playing.text = "OFF";
    }

    void Show(bool open)
    {
        if (open)
        {
            Refresh();
        }
        else PlayerPrefs.Save();
        list.gameObject.SetActive(false);
        panel.gameObject.SetActive(open);
        launcher.gameObject.SetActive(!open);
        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(open ? selected.transform.parent.gameObject : null);
    }

    void ShowPage(int number)
    {
        if (tracks.Length == 0) return;
        int count = (tracks.Length + Rows - 1) / Rows;
        page = (number + count) % count;
        pageNumber.text = $"{page + 1} / {count}";
        for (int i = 0; i < Rows; i++)
        {
            int index = page * Rows + i;
            rows[i].transform.parent.gameObject.SetActive(index < tracks.Length);
            if (index < tracks.Length)
            {
                rows[i].text = Title(tracks[index]);
                rows[i].color = index == selection ? Aqua : Mist;
            }
        }
        list.gameObject.SetActive(true);
        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(rows[0].transform.parent.gameObject);
    }

    RectTransform Menu(string name, string title, string action, UnityEngine.Events.UnityAction click)
    {
        var menu = Box(launcher, name, 150, 146, 270, 260, Navy);
        Label(menu, title, 0, 88, 250, 56, 30, Cyan);
        ButtonAt(menu, action, 0, 9, 236, 70, click);
        ButtonAt(menu, "MUSIC", 0, -75, 236, 70, () => Show(true), Cyan);
        return menu;
    }

    void Update()
    {
        if (!launcher) return;
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.tabKey.wasPressedThisFrame && EventSystem.current)
            {
                var group = list.gameObject.activeSelf ? list : panel.gameObject.activeSelf ? panel : launcher;
                var controls = group.GetComponentsInChildren<Selectable>();
                var current = EventSystem.current.currentSelectedGameObject;
                int i = Array.FindIndex(controls, item => item.gameObject == current);
                int next = i < 0 ? 0 : (i + (keyboard.shiftKey.isPressed ? -1 : 1) + controls.Length) % controls.Length;
                if (controls.Length > 0) EventSystem.current.SetSelectedGameObject(controls[next].gameObject);
            }
            if (keyboard.mKey.wasPressedThisFrame) Show(!panel.gameObject.activeSelf);
            else if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (list.gameObject.activeSelf)
                {
                    list.gameObject.SetActive(false);
                    if (EventSystem.current) EventSystem.current.SetSelectedGameObject(selected.transform.parent.gameObject);
                }
                else if (panel.gameObject.activeSelf) Show(false);
                else if (ownsPause) ResumeGame();
                else if (started) PauseGame();
            }
        }
        if (!launcher.gameObject.activeSelf) return;
        bool frozen = ownsPause && Time.timeScale == 0;
        mainMenu.gameObject.SetActive(!started && !frozen);
        gameMenu.gameObject.SetActive(started && !frozen);
        pauseMenu.gameObject.SetActive(frozen);
    }

    void PauseGame()
    {
        if (Time.timeScale == 0) return;
        previousSpeed = Time.timeScale;
        ownsPause = true;
        Time.timeScale = 0;
    }

    void ResumeGame()
    {
        if (!ownsPause) return;
        ownsPause = false;
        if (Time.timeScale == 0) Time.timeScale = previousSpeed;
    }

    void OnDisable() => ResumeGame();

    void Build()
    {
        launcher = Rect(transform, "Menus", 0, 0, 600, 600);
        mainMenu = Menu("Main Menu", "PINGPONG 3D", "START", () => started = true);
        pauseMenu = Menu("Pause Menu", "PAUSED", "RESUME", ResumeGame);
        gameMenu = Rect(launcher, "Game", 178, 190, 200, 170);
        ButtonAt(gameMenu, "MUSIC", 0, 42, 190, 72, () => Show(true), Cyan);
        ButtonAt(gameMenu, "PAUSE", 0, -42, 190, 72, PauseGame);
        Update();
        rounded = Shape(false);
        triangle = Shape(true);
        panel = Surface(transform, "MUSIC SETTINGS", 0, 0, 600, 660, Background, 24);
        var heading = Label(panel, "MUSIC SETTINGS", -35, 270, 350, 48, 30, Color.white);
        heading.fontStyle = FontStyle.Bold;
        heading.alignment = TextAnchor.MiddleLeft;
        for (int i = 0; i < 5; i++)
            Surface(panel, "Wave", -260 + 8*i, 270, 4, new[] {12, 26, 40, 22, 12}[i], Aqua, 2, false);
        var close = Control(panel, "CLOSE", 240, 270, 50, 50, () => Show(false));
        Stroke(close, 0, 0, 23, 45);
        Stroke(close, 0, 0, 23, -45);
        Box(panel, "Divider", 0, 219, 522, 1, Edge);
        Caption("SELECT TRACK", 181);
        Surface(panel, "Selection", 0, 118, 526, 76, Slate, 12);
        var track = Control(panel, "Track", -30, 118, 460, 72, ToggleList, true);
        selected = Label(track, "", 4, 0, 430, 62, 22, Color.white);
        selected.alignment = TextAnchor.MiddleLeft;
        var arrow = Control(panel, "v", 230, 118, 58, 72, ToggleList, true);
        Stroke(arrow, -5, 0, 15, -45);
        Stroke(arrow, 5, 0, 15, 45);

        Label(panel, "NOW PLAYING", 0, 37, 500, 30, 17, Aqua).fontStyle = FontStyle.Bold;
        playing = Label(panel, "OFF", 0, -12, 520, 64, 26, Color.white);
        var play = Control(panel, "PLAY", 0, -103, 88, 88, () => Play(0));
        Arrow(play, 4, 34, Background);
        var prev = Control(panel, "PREVIOUS", -113, -103, 60, 60, () => Play(-1), true);
        Arrow(prev, 2, -22, Color.white);
        Stroke(prev, -12, 0, 24, 90);
        var next = Control(panel, "NEXT", 113, -103, 60, 60, () => Play(1), true);
        Arrow(next, -2, 22, Color.white);
        Stroke(next, 12, 0, 24, 90);

        var pause = Secondary("PAUSE", -179, () => Pause(true));
        Stroke(pause, -48, 0, 16, 90);
        Stroke(pause, -41, 0, 16, 90);
        var resume = Secondary("RESUME", 0, () => Pause(false));
        Arrow(resume, -53, 14, Aqua);
        var stop = Secondary("STOP", 179, Stop);
        Surface(stop, "Square", -40, 0, 14, 14, Aqua, 3, false);
        Box(panel, "Divider", 0, -238, 522, 1, Edge);
        BuildSlider();

        list = Surface(panel, "Tracks", 0, -115, 528, 376, Background, 14);
        for (int i = 0; i < Rows; i++)
        {
            int row = i;
            var option = Control(list, "Track " + i, 0, 147 - 62*i, 508, 58,
                () => Choose(page * Rows + row), true);
            rows[i] = Label(option, "", 0, 0, 474, 54, 21, Mist);
            rows[i].alignment = TextAnchor.MiddleLeft;
        }
        var back = Control(list, "<", -94, -156, 62, 44, () => ShowPage(page - 1), true);
        Arrow(back, 0, -15, Mist);
        pageNumber = Label(list, "", 0, -156, 120, 44, 18, Mist);
        var forward = Control(list, ">", 94, -156, 62, 44, () => ShowPage(page + 1), true);
        Arrow(forward, 0, 15, Mist);
        foreach (var rect in new[] { launcher, panel })
        {
            rect.anchorMin = rect.anchorMax = new Vector2(1, .5f);
            rect.anchoredPosition = new Vector2(-332, 0);
        }
        panel.gameObject.SetActive(false);
        list.gameObject.SetActive(false);
    }

    void ToggleList()
    {
        if (list.gameObject.activeSelf) list.gameObject.SetActive(false);
        else ShowPage(selection / Rows);
    }

    void BuildSlider()
    {
        volume = Label(panel, "", -184, -282, 158, 46, 19, Mist);
        volume.alignment = TextAnchor.MiddleLeft;
        var area = Box(panel, "Volume", 85, -282, 364, 48, Color.clear);
        var rail = Surface(area, "Rail", 0, 0, 338, 6, Edge, 3, false);
        var fill = Surface(rail, "Level", 0, 0, 0, 0, Aqua, 3, false);
        var handle = Surface(rail, "Handle", 0, 0, 22, 16, Aqua, 11, false);
        var slider = area.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.maxValue = 100;
        slider.wholeNumbers = true;
        slider.value = source.volume * 100;
        volume.text = $"VOLUME {slider.value:0}%";
        slider.onValueChanged.AddListener(value =>
        {
            source.volume = value / 100;
            volume.text = $"VOLUME {value:0}%";
            PlayerPrefs.SetFloat(VolumeKey, source.volume);
        });
    }

    // One sliced disc for all rounded surfaces and one triangle for transport icons.
    static Sprite Shape(bool arrow)
    {
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x + .5f - 48, dy = y + .5f - 48;
            float distance = arrow ? Mathf.Min(dx + 47, 47 - dx - 2 * Mathf.Abs(dy))
                : 47 - Mathf.Sqrt(dx * dx + dy * dy);
            texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(distance + .5f)));
        }
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f,
            100, 0, SpriteMeshType.FullRect, arrow ? Vector4.zero : Vector4.one * 47);
    }

    void OnDestroy()
    {
        foreach (var sprite in new[] { rounded, triangle })
        {
            if (!sprite) continue;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }

    RectTransform Surface(Transform parent, string name, float x, float y, float w, float h,
        Color color, float radius, bool border = true)
    {
        var rect = Box(parent, name, x, y, w, h, border ? Edge : color);
        var image = rect.GetComponent<Image>();
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 47 / radius;
        if (border)
            Surface(rect, "Interior", 0, 0, w - 3, h - 3, color, radius - 1.5f, false)
                .GetComponent<Image>().raycastTarget = false;
        return rect;
    }

    RectTransform Control(Transform parent, string name, int x, int y, int w, int h,
        UnityEngine.Events.UnityAction action, bool flat = false)
    {
        bool play = name == "PLAY";
        var rect = Surface(parent, name, x, y, w, h, play ? Aqua : flat ? Color.white : Slate,
            play ? 44 : 10, !flat && !play);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        var colors = button.colors;
        colors.normalColor = flat ? Color.clear : Color.white;
        colors.highlightedColor = flat ? new Color(.44f, .84f, .91f, .15f) : new Color(.8f, .97f, 1);
        colors.selectedColor = flat ? new Color(.44f, .84f, .91f, .21f) : Aqua;
        colors.pressedColor = flat ? new Color(.44f, .84f, .91f, .3f) : Color.gray;
        button.colors = colors;
        button.onClick.AddListener(action);
        return rect;
    }

    RectTransform Secondary(string title, int x, UnityEngine.Events.UnityAction action)
    {
        var rect = Control(panel, title, x, -190, 164, 52, action);
        Label(rect, title, 13, 0, 112, 36, 18, Mist);
        return rect;
    }

    void Caption(string title, int y)
    {
        var label = Label(panel, title, 0, y, 522, 28, 17, Mist);
        label.alignment = TextAnchor.MiddleLeft;
        label.fontStyle = FontStyle.Bold;
    }

    void Stroke(Transform parent, int x, int y, int length, int angle)
    {
        var line = Surface(parent, "Stroke", x, y, length, 3, Mist, 1.5f, false);
        line.localRotation = Quaternion.Euler(0, 0, angle);
        line.GetComponent<Image>().raycastTarget = false;
    }

    void Arrow(Transform parent, int x, int size, Color color)
    {
        var icon = Box(parent, "Triangle", x, 0, Mathf.Abs(size) * .88f, Mathf.Abs(size), color);
        icon.GetComponent<Image>().sprite = triangle;
        icon.GetComponent<Image>().raycastTarget = false;
        if (size < 0) icon.localRotation = Quaternion.Euler(0, 0, 180);
    }

    static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    static RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var rect = Rect(parent, name, x, y, w, h);
        rect.gameObject.AddComponent<Image>().color = color;
        return rect;
    }

    Text Label(Transform parent, string title, float x, float y, float w, float h, int size, Color color)
    {
        var text = Rect(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 14;
        text.resizeTextMaxSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.supportRichText = false;
        text.color = color;
        text.text = title;
        return text;
    }

    Text ButtonAt(Transform parent, string title, int x, int y, int w, int h,
        UnityEngine.Events.UnityAction action, Color? accent = null)
    {
        var rect = Box(parent, title, x, y, w, h, accent ?? Blue);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        var colors = button.colors;
        colors.highlightedColor = new Color(1.4f, 1.55f, 1.65f);
        colors.selectedColor = new Color(.6f, 1f, .75f);
        colors.pressedColor = Color.gray;
        colors.colorMultiplier = 1.2f;
        button.colors = colors;
        button.onClick.AddListener(action);
        return Label(rect, title, 0, 0, w - 12, h - 6, 26, accent.HasValue ? Navy : Color.white);
    }
}
