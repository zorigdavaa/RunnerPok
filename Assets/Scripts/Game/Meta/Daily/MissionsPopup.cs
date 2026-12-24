using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The daily missions window, and the home page button that opens it.</summary>
public class MissionsPopup : MonoBehaviour
{
    [SerializeField] GameObject window;
    [SerializeField] Button openButton, closeButton;
    [SerializeField] GameObject badge;
    [SerializeField] TextMeshProUGUI badgeLabel, timeLabel;
    [SerializeField] List<MissionRow> rows;
    float nextCheck;

    void Awake()
    {
        openButton.onClick.AddListener(() => { Refresh(); window.SetActive(true); });
        closeButton.onClick.AddListener(() => window.SetActive(false));
        window.SetActive(false);
    }

    void OnEnable() { Daily.Changed += Refresh; Refresh(); }
    void OnDisable() => Daily.Changed -= Refresh;

    void Update()
    {
        if (Time.unscaledTime >= nextCheck && openButton.gameObject.activeInHierarchy) Refresh(); // the clock, and midnight
    }

    void Refresh()
    {
        nextCheck = Time.unscaledTime + 1f;
        if (!openButton.gameObject.activeInHierarchy) return; // nobody sees it during a run
        int ready = Daily.MissionsToClaim;
        badge.SetActive(ready > 0);
        badgeLabel.text = ready.ToString();
        timeLabel.text = "NEW MISSIONS IN " + Daily.TimeLeft;
        for (int i = 0; i < rows.Count; i++) rows[i].Show(i);
    }
}
