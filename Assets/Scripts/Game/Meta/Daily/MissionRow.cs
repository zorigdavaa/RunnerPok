using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One daily mission: how far it is, and the button that pays it.</summary>
public class MissionRow : MonoBehaviour
{
    [SerializeField] Image icon, iconBack, buttonBack;
    [SerializeField] RectTransform fill;
    [SerializeField] TextMeshProUGUI title, count, reward;
    [SerializeField] Button button;
    [SerializeField] GameObject check;
    [SerializeField] Color ready = Color.green, notYet = Color.grey;
    int slot;

    void Awake() => button.onClick.AddListener(Claim);

    public void Show(int index)
    {
        slot = index;
        var mission = Daily.Mission(slot);
        bool done = Daily.IsDone(slot), claimed = Daily.IsClaimed(slot);
        icon.sprite = mission.icon;
        iconBack.color = mission.color;
        title.text = mission.Title.ToUpper();
        count.text = Daily.Progress(slot).ToString("N0") + " / " + mission.goal.ToString("N0");
        float share = (float)Daily.Progress(slot) / mission.goal;
        fill.anchorMax = new Vector2(Mathf.Max(0.08f, share), 1);
        fill.gameObject.SetActive(share > 0);
        reward.text = mission.coins.ToString("N0");
        button.gameObject.SetActive(!claimed);
        check.SetActive(claimed);
        button.interactable = done;
        buttonBack.color = done ? ready : notYet;
    }

    void Claim()
    {
        int coins = Daily.Claim(slot);
        if (coins <= 0) return;
        MenuSound.Reward();
        Toast.Show("+" + coins + " coins");
    }
}
