using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class BoardSettingsMenu : MonoBehaviour
{
    [SerializeField] private Transform playerRig;

    private const string HeightPreference = "SandySums.TableHeightCm";
    private const string MusicPreference = "SandySums.MusicPercent";
    private const string EffectsPreference = "SandySums.EffectsPercent";
    private const int HeightLimit = 30;
    private const int HeightStep = 5;
    private const int VolumeStep = 10;
    private BoardMatch match;
    private BoardAudio boardAudio;
    private Button buttonTemplate;
    private Text textTemplate;
    private RectTransform surface;
    private RectTransform options;
    private Button launcher;
    private Image background;
    private Vector3 launcherPosition;
    private Vector2 launcherSize;
    private Vector3 menuPosition;
    private Vector2 menuSize;
    private float originalRigHeight;
    private int height;
    private int music;
    private int effects;
    private Adjustment heightControl;
    private Adjustment musicControl;
    private Adjustment effectsControl;

    private sealed class Adjustment
    {
        public Text value;
        public Button decrease;
        public Button increase;

        public void Display(string text, int current, int minimum, int maximum)
        {
            value.text = text;
            decrease.interactable = current > minimum;
            increase.interactable = current < maximum;
        }
    }

    public void Initialize(BoardMatch board, BoardAudio matchAudio, RectTransform setupSurface,
        Button setupButton, Text setupText)
    {
        match = board;
        boardAudio = matchAudio;
        buttonTemplate = setupButton;
        textTemplate = setupText;
        surface = (RectTransform)transform;
        background = GetComponent<Image>();
        menuPosition = setupSurface.anchoredPosition3D;
        menuSize = setupSurface.rect.size;
        launcherPosition = menuPosition;
        launcherPosition.x = surface.anchoredPosition3D.x;
        launcherSize = surface.sizeDelta;
        originalRigHeight = playerRig.position.y;

        var optionGroup = new GameObject("Settings Options", typeof(RectTransform));
        optionGroup.layer = gameObject.layer;
        optionGroup.SetActive(false);
        options = (RectTransform)optionGroup.transform;
        options.SetParent(surface, false);
        SetRect(options, Vector2.zero, menuSize);

        launcher = AddButton(surface, "Settings", Vector2.zero, launcherSize, Open);
        AddLabel("Settings", new Vector2(0f, 111f), new Vector2(400f, 42f), 32, TextAnchor.MiddleCenter);
        heightControl = AddAdjustment("Table height", 61f,
            () => ChangeHeight(-HeightStep), () => ChangeHeight(HeightStep));
        musicControl = AddAdjustment("Music", 9f,
            () => ChangeVolume(true, -VolumeStep), () => ChangeVolume(true, VolumeStep));
        effectsControl = AddAdjustment("Effects", -43f,
            () => ChangeVolume(false, -VolumeStep), () => ChangeVolume(false, VolumeStep));
        AddButton(options, "Resume", new Vector2(-108f, -106f), new Vector2(178f, 48f), Resume);
        AddButton(options, "Exit", new Vector2(108f, -106f), new Vector2(178f, 48f), Exit);

        height = Mathf.Clamp(PlayerPrefs.GetInt(HeightPreference), -HeightLimit, HeightLimit);
        music = Mathf.Clamp(PlayerPrefs.GetInt(MusicPreference, 100), 0, 100);
        effects = Mathf.Clamp(PlayerPrefs.GetInt(EffectsPreference, 100), 0, 100);
        ApplyHeight();
        ApplyVolumes();
        ShowOptions(false);
        gameObject.SetActive(true);
    }

    private void Open()
    {
        if (match.SetSettingsOpen(true))
            ShowOptions(true);
    }

    private void Resume()
    {
        if (!match.SetSettingsOpen(false))
            return;

        PlayerPrefs.Save();
        ShowOptions(false);
    }

    private void Exit()
    {
        PlayerPrefs.Save();
        match.ExitGame();
    }

    private void ShowOptions(bool open)
    {
        options.gameObject.SetActive(open);
        launcher.gameObject.SetActive(!open);
        background.enabled = open;
        surface.sizeDelta = open ? menuSize : launcherSize;
        surface.anchoredPosition3D = open ? menuPosition : launcherPosition;
    }

    private void ChangeHeight(int amount)
    {
        height = Mathf.Clamp(height + amount, -HeightLimit, HeightLimit);
        PlayerPrefs.SetInt(HeightPreference, height);
        ApplyHeight();
    }

    private void ApplyHeight()
    {
        // Move the entire tracked rig so the camera and both controllers stay together.
        Vector3 position = playerRig.position;
        position.y = originalRigHeight - height * 0.01f;
        playerRig.position = position;
        heightControl.Display($"{height:+0;-0;0} cm", height, -HeightLimit, HeightLimit);
    }

    private void ChangeVolume(bool isMusic, int amount)
    {
        if (isMusic)
        {
            music = Mathf.Clamp(music + amount, 0, 100);
            PlayerPrefs.SetInt(MusicPreference, music);
        }
        else
        {
            effects = Mathf.Clamp(effects + amount, 0, 100);
            PlayerPrefs.SetInt(EffectsPreference, effects);
        }

        ApplyVolumes();
        if (!isMusic)
            boardAudio?.PlayCardDraw(0, false);
    }

    private void ApplyVolumes()
    {
        boardAudio?.SetVolumeLevels(music / 100f, effects / 100f);
        musicControl.Display($"{music}%", music, 0, 100);
        effectsControl.Display($"{effects}%", effects, 0, 100);
    }

    private Adjustment AddAdjustment(string label, float y, UnityAction decrease, UnityAction increase)
    {
        AddLabel(label, new Vector2(-112f, y), new Vector2(182f, 44f), 25, TextAnchor.MiddleLeft);
        return new Adjustment
        {
            value = AddLabel(string.Empty, new Vector2(104f, y), new Vector2(92f, 44f), 22, TextAnchor.MiddleCenter),
            decrease = AddButton(options, "−", new Vector2(27f, y), new Vector2(54f, 44f), decrease),
            increase = AddButton(options, "+", new Vector2(181f, y), new Vector2(54f, 44f), increase)
        };
    }

    private Button AddButton(Transform parent, string caption, Vector2 position, Vector2 size, UnityAction clicked)
    {
        Button button = Instantiate(buttonTemplate, parent, false);
        button.name = caption;
        SetRect((RectTransform)button.transform, position, size);
        Text label = button.GetComponentInChildren<Text>(true);
        label.text = caption;
        SetRect(label.rectTransform, Vector2.zero, size - new Vector2(8f, 0f));
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(clicked);
        return button;
    }

    private Text AddLabel(string caption, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
    {
        Text label = Instantiate(textTemplate, options, false);
        label.name = caption;
        label.text = caption;
        label.fontSize = fontSize;
        label.alignment = alignment;
        SetRect(label.rectTransform, position, size);
        return label;
    }

    private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition3D = position;
        rect.sizeDelta = size;
    }
}
