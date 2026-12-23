using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ZPackage;

public class UIBar : MonoBehaviour
{
    [SerializeField] Image BarRight;
    [SerializeField] Image BarLeft;
    [SerializeField] Image Fill;
    [SerializeField] Color fillColor;
    [SerializeField] Color backGroundColor;

    // Start is called before the first frame update
    void Start()
    {
        Initcolor();
    }

    private void Initcolor()
    {
        BarLeft.color = backGroundColor;
        BarRight.color = backGroundColor;
        Fill.color = fillColor;
    }
    const float FillPerSecond = 2.5f;
    float target = -1;
    public void FillHealthBar(float value)
    {
        target = value;
        if (!isActiveAndEnabled) Fill.fillAmount = value;
    }

    void Update()
    {
        if (target >= 0 && Fill.fillAmount != target) Fill.fillAmount = Mathf.MoveTowards(Fill.fillAmount, target, FillPerSecond * Time.unscaledDeltaTime);
    }

    internal void OnTop()
    {
        Z.CanM.SetLastDamageCanvas(Fill.canvas);
    }
}
