using UnityEngine;
using ZPackage;

/// <summary>The moving piece of road a fight happens on. Positions here are local to it: x is sideways, z is ahead.</summary>
public static class Arena
{
    public const float HalfWidth = 7f;

    public static Transform Root => Z.Player.Movement.playerParent;
    public static bool Fighting => Z.Player && Z.Player.IsAlive && Z.Player.GetState() == PlayerState.Fight;
    public static Vector3 PlayerPosition => Root.InverseTransformPoint(Z.Player.transform.position);
    public static float DamageScale => Difficulty.EnemyDamage * (Z.LS.LastInstLvl ? Z.LS.LastInstLvl.DamageMultiplier : 1f);

    public static Vector3 Clamp(Vector3 local, float edge = 0.5f)
    {
        local.x = Mathf.Clamp(local.x, -HalfWidth + edge, HalfWidth - edge);
        return local;
    }

    public static void HurtPlayer(float damage)
    {
        if (Fighting) Z.Player.TakeDamage(new DamageData(ElementType.Normal, damage * DamageScale));
    }

    public static void Burst(GameObject effect, Vector3 local, float scale = 1f)
    {
        if (!effect) return;
        GameObject made = Object.Instantiate(effect, Root.TransformPoint(local), effect.transform.rotation, Root);
        made.transform.localScale *= scale;
        Object.Destroy(made, 2.5f);
    }
}
