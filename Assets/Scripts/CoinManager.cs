using System;
using UnityEngine;
using ZPackage;

public class CoinManager : GenericSingleton<CoinManager>
{


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        if (true)
        {

        }
    }
    public void RandomInsCoin(Level level)
    {
        // Not designed yet. Levels call this on start, so it must not throw.
    }
}
