using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using TMPro;
using ZPackage;

public class ChooseSkill : MonoBehaviour
{
    public Image SkillImage;
    public TextMeshProUGUI TextDescription;
    [Tooltip("Coloured by how rare the skill is.")]
    public Image Frame;
    public SkillSO skill;
    Button Button;
    // Start is called before the first frame update
    void Start()
    {
        Button = GetComponent<Button>();
        Button.onClick.AddListener(Choose);
    }

    public void SetSkill(SkillSO skillComing)
    {
        skill = skillComing;
        SkillImage.sprite = skill.Sprite;
        int owned = Z.Player.SkillCount(skill);
        string level = skill.maxLevel > 1 ? $"LEVEL {owned + 1}/{skill.maxLevel}" : skill.rarity.ToString().ToUpper();
        TextDescription.text = $"<size=125%>{skill.Title.ToUpper()}</size>\n{skill.Text}\n<size=72%><color=#8A93A8>{level}</color></size>";
        if (Frame) Frame.color = FrameColor(skill.rarity);
        gameObject.SetActive(true);
    }
    static Color FrameColor(Rarity rarity) => rarity switch
    {
        Rarity.Common => new Color(0.36f, 0.72f, 0.42f),
        Rarity.Rare => new Color(0.25f, 0.6f, 0.93f),
        _ => new Color(0.6f, 0.4f, 0.9f)
    };
    public void Choose()
    {
        Z.Player.AddToSkill(skill);
        // skill.Equip();
        Skills.Instance.PlayerChosen(this);
    }
}
