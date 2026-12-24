using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZPackage;

public class Coin : BaseCollectAble
{
    public override void BenefitPLayer()
    {
        int value = PlayerProfile.ValueOfPickedCoin();
        Z.GM.Coin += value;
        Daily.Add(MissionKind.CollectCoins, value);
        PlayerFeel.CoinArrived();
    }
}
