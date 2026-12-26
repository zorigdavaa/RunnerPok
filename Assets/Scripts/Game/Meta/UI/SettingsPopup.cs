using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZPackage;

/// <summary>Sound and music, and pause while running.</summary>
public class SettingsPopup : MonoBehaviour
{
    [SerializeField] GameObject window;
    [SerializeField] RectTransform panel;
    [SerializeField] TextMeshProUGUI title;
    [SerializeField] Button soundButton, musicButton, resumeButton, homeButton, closeButton;
    [SerializeField] Image soundImage, musicImage;
    [SerializeField] TextMeshProUGUI soundLabel, musicLabel;
    [SerializeField] GameObject cheats;
    [SerializeField] Color on = Color.green, off = Color.grey;
    float timeBefore = 1;

    void Awake()
    {
        soundButton.onClick.AddListener(() => { SoundManager.Instance.ToggleMute(); Refresh(); });
        musicButton.onClick.AddListener(() => { SoundManager.Instance.ToggleMusic(); Refresh(); });
        resumeButton.onClick.AddListener(Close);
        closeButton.onClick.AddListener(Close);
        homeButton.onClick.AddListener(() => { Time.timeScale = 1; GameManager.Instance.RestartGame(); });
        cheats.SetActive(false);
        window.SetActive(false);
    }

    public void Open()
    {
        if (window.activeSelf) return;
        bool running = GameManager.Instance.State == GameState.Playing;
        title.text = running ? "PAUSED" : "SETTINGS";
        resumeButton.gameObject.SetActive(running);
        homeButton.gameObject.SetActive(running);
        panel.sizeDelta = new Vector2(panel.sizeDelta.x, running ? 870 : 530);
        timeBefore = PlayerFeel.SlowingTime ? 1 : Time.timeScale; // not the short slow-down of a hit
        Time.timeScale = 0;
        Refresh();
        window.SetActive(true);
    }

    public void Close()
    {
        window.SetActive(false);
        Time.timeScale = timeBefore;
    }

    void Refresh()
    {
        var sound = SoundManager.Instance;
        Show(soundImage, soundLabel, "SOUND", !sound.IsMuted());
        Show(musicImage, musicLabel, "MUSIC", !sound.IsMusicOff());
    }

    void Show(Image image, TextMeshProUGUI label, string name, bool isOn)
    {
        image.color = isOn ? on : off;
        label.text = name + (isOn ? "  ON" : "  OFF");
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && GameManager.Instance.State == GameState.Playing) Open();
    }
}
