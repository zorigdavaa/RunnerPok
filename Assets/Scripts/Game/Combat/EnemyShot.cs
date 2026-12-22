using System.Collections.Generic;
using UnityEngine;

/// <summary>An enemy projectile: flies straight, or turns after the player for its first seconds.</summary>
public class EnemyShot : Projectile
{
    public static readonly List<EnemyShot> Active = new List<EnemyShot>();

    float homingTime, turnSpeed, spin;
    Transform model;

    public static EnemyShot Fire(GameObject model, Vector3 local, Vector3 direction, float speed, float damage, float size = 0.5f)
    {
        var made = new GameObject("Enemy Shot");
        made.transform.SetParent(Arena.Root, false);
        made.transform.localPosition = local;
        made.transform.localRotation = Quaternion.LookRotation(direction);
        var hitbox = made.AddComponent<SphereCollider>();
        hitbox.isTrigger = true;
        hitbox.radius = size;
        var shot = made.AddComponent<EnemyShot>();
        shot.model = Instantiate(model, made.transform).transform;
        shot.speed = speed;
        shot.damageData = new DamageData(ElementType.Normal, damage);
        Destroy(made, 6f);
        return shot;
    }

    public EnemyShot Homing(float seconds, float degreesPerSecond) { homingTime = seconds; turnSpeed = degreesPerSecond; return this; }
    public EnemyShot Spinning(float degreesPerSecond) { spin = degreesPerSecond; return this; }

    void OnEnable() => Active.Add(this);
    void OnDisable() => Active.Remove(this);

    public override void ProjMove()
    {
        if (!Arena.Fighting) { Destroy(gameObject); return; }
        if (homingTime > 0)
        {
            homingTime -= Time.deltaTime;
            Vector3 aim = Arena.PlayerPosition - transform.localPosition;
            aim.y = 0;
            // once it is level with the player it flies on, so a side step always shakes it off
            if (aim.sqrMagnitude > 2f && aim.z < 0)
                transform.localRotation = Quaternion.RotateTowards(transform.localRotation, Quaternion.LookRotation(aim), turnSpeed * Time.deltaTime);
        }
        transform.localPosition += transform.localRotation * Vector3.forward * speed * Time.deltaTime;
        if (spin != 0) model.Rotate(0, 0, spin * Time.deltaTime);
        if (transform.localPosition.z < -8) Destroy(gameObject);
    }
}
