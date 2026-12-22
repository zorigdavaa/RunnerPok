using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using ZPackage;

//IDea 
//BounceShuriken
//PiercingShuriken
//PoisonShuriken
//BombShuriken
//LightningShuriken
//SeekingShuriken
public class Shuriken : BaseEquipedItem, IPoolItem<Shuriken>
{
    public ObjectPool<Shuriken> Pool { get; set; }
    protected Coroutine AutoGotoPoolCor;
    protected Transform Graphics;
    bool isReleased = false;



    public void GetFrompool()
    {
        gameObject.SetActive(true);
        isReleased = false;
        struck.Clear();
        PlayerCombat combat = PlayerCombat.For(Z.Player);
        pierceLeft = combat.Pierce;
        if (normalSize == Vector3.zero) normalSize = transform.localScale;
        transform.localScale = normalSize * combat.BladeSize;
        transform.rotation = Quaternion.identity;
        // transform.position = Vector3.zero;
        AutoGotoPoolCor = StartCoroutine(LocalCoroutine());
        IEnumerator LocalCoroutine()
        {
            yield return new WaitForSeconds(data.BaseRange);
            Pool.Release(this);
            AutoGotoPoolCor = null;

        }
    }
    //Should Only called from Release
    public virtual void GotoPool()
    {
        isReleased = true;
        gameObject.SetActive(false);
        transform.position = Vector3.zero;
    }

    // Start is called before the first frame update
    protected virtual void Start()
    {
        Graphics = transform.GetChild(0);
        // Z.Player.OnStateChanged += OnPlayerStateChange;
    }

    protected float speed = 26; // in a fight
    protected const float RunSpeed = 1.75f; // shots must outrun the player on the road

    protected readonly List<Enemy> struck = new List<Enemy>();
    protected int pierceLeft;
    Vector3 normalSize;
    // Update is called once per frame
    void Update()
    {
        ShurikenBehavior();
    }

    public virtual void ShurikenBehavior()
    {
        Graphics.Rotate(0, 360 * Time.deltaTime, 0);
        if (Z.Player.GetState() == PlayerState.Fight)
        {

            transform.localPosition += transform.forward * speed * Time.deltaTime;
        }
        else
        {
            transform.localPosition += transform.forward * speed * RunSpeed * Time.deltaTime;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Enemy enemy = other.GetComponent<Enemy>();
        Impact(enemy);
    }

    public virtual void Impact(Enemy enemy)
    {
        if (enemy && enemy.IsAlive && !isReleased && !struck.Contains(enemy))
        {
            struck.Add(enemy);
            PlayerCombat.For(Z.Player).Hit(enemy, DamageData, transform.position);
            if (pierceLeft > 0)
            {
                pierceLeft--;
                OnPierced();
                return;
            }
            Pool.Release(this);
            if (AutoGotoPoolCor != null)
            {
                StopCoroutine(AutoGotoPoolCor);
                AutoGotoPoolCor = null;
            }
        }
    }
    protected virtual void OnPierced()
    {

    }
    public virtual void OnShoot(Player player)
    {

    }
}
