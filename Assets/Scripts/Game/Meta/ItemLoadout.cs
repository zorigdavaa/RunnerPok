using System.Collections.Generic;
using UnityEngine;
using ZPackage;

/// <summary>Puts the worn items and stat bonuses on the player, and on the copy shown in the item menu.</summary>
public class ItemLoadout : MonoBehaviour
{
    [SerializeField] CamPlayer preview;
    static readonly WhereSlot[] Slots = { WhereSlot.Hand, WhereSlot.OtherHand, WhereSlot.Head, WhereSlot.Chest, WhereSlot.Foot, WhereSlot.Necklace };

    readonly Dictionary<WhereSlot, ItemInstanceUI> worn = new Dictionary<WhereSlot, ItemInstanceUI>();
    float health, armor, attackSpeed;

    void Start()
    {
        PlayerProfile.Changed += Apply;
        Apply();
    }

    void OnDestroy() => PlayerProfile.Changed -= Apply;

    void Apply()
    {
        // Gear is picked before a run. During one, only the coins change.
        if (GameManager.Instance.State != GameState.Starting) return;
        foreach (var slot in Slots) Wear(slot, PlayerProfile.EquippedIn(slot));

        var stats = Z.Player.Stats;
        float newHealth = PlayerProfile.Bonus(StatKind.MaxHealth);
        float newArmor = PlayerProfile.Bonus(StatKind.Armor);
        float newSpeed = PlayerProfile.Bonus(StatKind.AttackSpeed) / 100f;
        stats.Health.AddToMax(newHealth - health);
        stats.Armor.RemoveModifier(armor);
        stats.Armor.AddModifier(newArmor);
        stats.AttackSpeed.RemoveModifier(attackSpeed);
        stats.AttackSpeed.AddModifier(newSpeed);
        (health, armor, attackSpeed) = (newHealth, newArmor, newSpeed);
    }

    void Wear(WhereSlot slot, ItemData item)
    {
        worn.TryGetValue(slot, out var current);
        if (current && current.data == item)
        {
            current.level = PlayerProfile.LevelOf(item);
            return;
        }
        if (current)
        {
            Z.Player.UnequipItem(current);
            if (preview) preview.UnequipItem(current);
            Destroy(current.gameObject);
            worn.Remove(slot);
        }
        if (!item) return;

        var holder = new GameObject(item.name);
        holder.transform.SetParent(transform, false);
        ItemInstanceUI instance = slot == WhereSlot.OtherHand ? holder.AddComponent<OffHandItemUI>() : holder.AddComponent<ItemInstanceUI>();
        instance.data = item;
        instance.ID = item.name;
        instance.level = PlayerProfile.LevelOf(item);
        worn[slot] = instance;
        Z.Player.EquipItem(instance);
        if (preview) preview.EquipItem(instance);
    }
}
