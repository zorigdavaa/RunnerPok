using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The seven-day gift on the home page. The whole track is the button.</summary>
public class GiftTrack : MonoBehaviour
{
    [Serializable]
    public class Day
    {
        public RectTransform root;
        public Image back;
        public Image icon;
        public TextMeshProUGUI name, coins;
        public GameObject check;
    }

    [SerializeField] List<Day> days;
    [SerializeField] Button button;
    [SerializeField] TextMeshProUGUI status;
    [SerializeField] Color waiting = Color.grey, today = Color.yellow, taken = Color.green, prize = Color.magenta;
    float nextCheck, thanksUntil;
    int thanks;

    void Awake() => button.onClick.AddListener(Take);
    void OnEnable() { Daily.Changed += Refresh; Refresh(); }
    void OnDisable() => Daily.Changed -= Refresh;

    void Take()
    {
        int coins = Daily.TakeGift();
        if (coins <= 0) return;
        thanks = coins;
        thanksUntil = Time.unscaledTime + 2.5f;
        MenuSound.Reward();
        Refresh();
    }

    void Update()
    {
        if (Time.unscaledTime >= nextCheck) Refresh(); // the clock, and midnight
        if (Daily.GiftReady) days[Daily.GiftsOnTrack].root.localScale = Vector3.one * (1.05f + 0.05f * Mathf.Sin(Time.unscaledTime * 5f));
    }

    void Refresh()
    {
        nextCheck = Time.unscaledTime + 1f;
        bool ready = Daily.GiftReady;
        int done = Daily.GiftsOnTrack;
        for (int i = 0; i < days.Count; i++)
        {
            Day day = days[i];
            bool isToday = ready && i == done;
            day.back.color = i < done ? taken : isToday ? today : i == days.Count - 1 ? prize : waiting;
            day.check.SetActive(i < done);
            day.icon.color = i < done ? new Color(1, 1, 1, 0.35f) : Color.white;
            day.name.text = isToday ? "TODAY" : "DAY " + (i + 1);
            day.coins.text = Daily.GiftCoins(i).ToString("N0");
            day.root.localScale = Vector3.one;
        }
        button.interactable = ready;
        status.text = ready ? "TAP TO COLLECT" : Time.unscaledTime < thanksUntil ? "+" + thanks + " COINS!" : "NEXT IN " + Daily.TimeLeft;
    }
}
