using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeCard : MonoBehaviour
{
    [SerializeField] Image icon;
    [SerializeField] Image iconBack;
    [SerializeField] TextMeshProUGUI title;
    [SerializeField] TextMeshProUGUI effect;
    [SerializeField] TextMeshProUGUI levelLabel;
    [SerializeField] Image fill;
    [SerializeField] PriceTag price;
    UpgradeDef upgrade;

    public void Set(UpgradeDef def)
    {
        upgrade = def;
        icon.sprite = def.icon;
        iconBack.color = def.color;
        fill.color = def.color;
        title.text = def.title.ToUpper();
        price.button.onClick.AddListener(Buy);
    }

    public void Refresh()
    {
        int level = PlayerProfile.LevelOf(upgrade);
        bool more = PlayerProfile.CanUpgrade(upgrade);
        string now = string.Format(upgrade.effect, (upgrade.perLevel * level).ToString("0.#"));
        effect.text = more ? now + "  <color=#2FA36B>> " + string.Format(upgrade.effect, (upgrade.perLevel * (level + 1)).ToString("0.#")) + "</color>" : now;
        levelLabel.text = "LV " + level;
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)level / upgrade.maxLevel), 1);
        fill.enabled = level > 0;
        if (more) price.ShowPrice(upgrade.CostAt(level));
        else price.ShowText("MAX", false);
    }

    void Buy()
    {
        if (PlayerProfile.TryUpgrade(upgrade)) MenuSound.Reward();
        else Toast.Show("Not enough coins");
    }
}
