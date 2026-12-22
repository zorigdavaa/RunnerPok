using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using ZPackage;

[CreateAssetMenu(fileName = "SKillSO", menuName = "Skill/SKillSO")]
public class SkillSO : ScriptableObject
{
    public Sprite Sprite;
    public string Title;
    [TextArea] public string Text;
    public SkillSO nextLevel;
    public int skillLevel = 1;
    public KeyValuePair<Character, BaseSkill> Weilders;
    public BaseSkill Prefab;
    public bool CanEquipOverlap = false;
    [Header("Choosing")]
    public Rarity rarity;
    [Tooltip("How often it can be taken in one level.")]
    public int maxLevel = 1;
    [Tooltip("First level it is offered on.")]
    public int fromLevel = 1;
    public virtual void Equip()
    {

    }

    public virtual void UnEquip()
    {
        throw new NotImplementedException();
    }
}
