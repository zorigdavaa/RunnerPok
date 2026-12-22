using System;
using System.Collections.Generic;
using UnityEngine;
using ZPackage;
using Random = UnityEngine.Random;

public class Skills : GenericSingleton<Skills>
{
    public List<SkillSO> AllSkills;
    public List<ChooseSkill> ChooseSkills;
    public List<SkillSO> ShowingSkills;
    public EventHandler OnChoose;

    // chance to be offered, by rarity; epic skills turn up more often in later levels
    static float Weight(SkillSO skill) => skill.rarity switch
    {
        Rarity.Common => 6f,
        Rarity.Rare => 3.5f,
        _ => Mathf.Min(2.5f, 1f + 0.1f * GameManager.Instance.Level)
    };

    static bool CanOffer(SkillSO skill)
    {
        return GameManager.Instance.Level >= skill.fromLevel && Z.Player.SkillCount(skill) < skill.maxLevel;
    }

    public void Show3Skills()
    {
        List<SkillSO> open = AllSkills.FindAll(CanOffer);
        ShowingSkills = new List<SkillSO>();
        foreach (ChooseSkill card in ChooseSkills)
        {
            card.gameObject.SetActive(open.Count > 0);
            if (open.Count == 0) continue;
            SkillSO picked = Pick(open);
            open.Remove(picked);
            ShowingSkills.Add(picked);
            card.SetSkill(picked);
        }
        gameObject.SetActive(true);
    }

    static SkillSO Pick(List<SkillSO> from)
    {
        float total = 0;
        foreach (SkillSO skill in from) total += Weight(skill);
        float roll = Random.value * total;
        foreach (SkillSO skill in from)
        {
            roll -= Weight(skill);
            if (roll <= 0) return skill;
        }
        return from[from.Count - 1];
    }

    const float RestShare = 0.15f; // picking a skill is also a short rest

    internal void PlayerChosen(ChooseSkill chooseSkill)
    {
        Analytics.Design("skill", "picked", chooseSkill.skill.name);
        StatMax health = Z.Player.Stats.Health;
        health.AddValue(health.GetMax() * RestShare);
        Z.Player.healthBar.FillHealthBar(health.GetPercent());
        OnChoose?.Invoke(chooseSkill, EventArgs.Empty);
        gameObject.SetActive(false);
    }
}
