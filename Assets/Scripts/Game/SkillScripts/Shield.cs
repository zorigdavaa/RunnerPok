using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZPackage;

public class Shield : BaseSkill
{
    public int Count = 5;
    public Renderer bubble;
    [Tooltip("Played when the last hit breaks it.")]
    public GameObject breakEffect;

    static readonly int Flash = Shader.PropertyToID("_Flash");
    MaterialPropertyBlock block;
    Vector3 bubbleSize;
    float flash;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        bubbleSize = bubble.transform.localScale;
    }

    void Update()
    {
        flash = Mathf.MoveTowards(flash, 0, Time.deltaTime * 4f);
        block.SetFloat(Flash, flash * 0.75f);
        bubble.SetPropertyBlock(block);
        float breathe = 1f + 0.025f * Mathf.Sin(Time.time * 3f) + 0.14f * flash;
        bubble.transform.localScale = bubbleSize * breathe;
    }


    public Action<object, object> OnDestroyEvent { get; internal set; }

    // Start is called before the first frame update
    public override void OnEquipped()
    {
        Z.Player.OnBeforeDamdageTaken += OnBeforeDamdageTaken;
        OnDestroyEvent += Use;
    }
    public override void Use(object sender, object e)
    {
        Z.Player.RemoveSkill(this);
    }

    private void OnBeforeDamdageTaken(ref float damage)
    {
        if (damage == 0) return; // something else already stopped it
        damage = 0;
        DecreaseCount();
    }

    public void DecreaseCount()
    {
        Count--;
        flash = 1;
        if (Count <= 0)
        {
            Z.Player.OnBeforeDamdageTaken -= OnBeforeDamdageTaken;
            PlayerCombat.Effect(breakEffect, bubble.transform.position);
            OnDestroyEvent?.Invoke(gameObject, null);
        }
    }

    public override void OnUnEquip()
    {

    }
}
