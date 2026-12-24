using System.Collections.Generic;
using UnityEngine;
using ZPackage;

/// <summary>Coins that burst out of beaten enemies, bounce, and then fly to the player by themselves.</summary>
public class HordeCoins : MonoBehaviour
{
    const int MostShown = 110;
    const int MostInBurst = 14;
    const float LieSeconds = 0.55f;

    class Flying { public Transform Body; public Vector3 Speed; public float Age, Lies; public int Worth; }

    readonly List<Flying> flying = new List<Flying>();
    readonly Stack<Flying> spare = new Stack<Flying>();
    GameObject look;

    void Awake()
    {
        // only what is seen of the coin: the pick-up itself is done here
        look = Instantiate(HordeSettings.Instance.coin, transform);
        look.SetActive(false);
        foreach (var part in look.GetComponentsInChildren<Collider>(true)) Destroy(part);
        foreach (var part in look.GetComponentsInChildren<Coin>(true)) Destroy(part);
    }

    /// <summary>A shower of coins worth this much. Large sums use coins that are worth more than one.</summary>
    public void Burst(Vector3 local, int worth)
    {
        int count = Mathf.Min(worth, MostInBurst, MostShown - flying.Count);
        if (count <= 0) { Pay(worth); return; }
        local.y = 0.6f;
        for (int i = 0; i < count; i++)
        {
            Flying coin = spare.Count > 0 ? spare.Pop() : new Flying { Body = Instantiate(look, Arena.Root).transform };
            coin.Worth = worth / count + (i < worth % count ? 1 : 0);
            coin.Age = 0;
            coin.Lies = LieSeconds + Random.Range(0f, 0.35f);
            float spread = count > 3 ? 5f : 2.5f;
            coin.Speed = new Vector3(Random.Range(-spread, spread), Random.Range(7f, 11f), Random.Range(-spread, spread));
            coin.Body.localPosition = local;
            coin.Body.localScale = Vector3.one * 1.25f;
            coin.Body.gameObject.SetActive(true);
            flying.Add(coin);
        }
    }

    void Update()
    {
        float step = Time.deltaTime;
        if (step <= 0) return;
        Vector3 goal = Arena.PlayerPosition + Vector3.up;
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            Flying coin = flying[i];
            coin.Age += step;
            Vector3 at = coin.Body.localPosition;
            if (coin.Age < coin.Lies)
            {
                coin.Speed += Vector3.down * (32f * step);
                at += coin.Speed * step;
                if (at.y < 0.5f) { at.y = 0.5f; coin.Speed = new Vector3(coin.Speed.x * 0.6f, -coin.Speed.y * 0.5f, coin.Speed.z * 0.6f); }
            }
            else
            {
                at = Vector3.MoveTowards(at, goal, (10f + 90f * (coin.Age - coin.Lies)) * step);
                if ((at - goal).sqrMagnitude < 0.5f)
                {
                    PlayerFeel.PickedUp(coin.Body.position);
                    Pay(coin.Worth);
                    Store(i);
                    continue;
                }
            }
            coin.Body.localPosition = at;
            coin.Body.Rotate(0, 400f * step, 0, Space.World);
        }
    }

    void Store(int index)
    {
        Flying coin = flying[index];
        coin.Body.gameObject.SetActive(false);
        spare.Push(coin);
        flying[index] = flying[flying.Count - 1];
        flying.RemoveAt(flying.Count - 1);
    }

    static void Pay(int worth)
    {
        int value = 0;
        for (int i = 0; i < worth; i++) value += PlayerProfile.ValueOfPickedCoin();
        if (value <= 0) return;
        Z.GM.Coin += value;
        Daily.Add(MissionKind.CollectCoins, value);
        PlayerFeel.CoinArrived();
    }

    /// <summary>The run is over: nothing that was earned is lost.</summary>
    public void CollectAll()
    {
        for (int i = flying.Count - 1; i >= 0; i--) { Pay(flying[i].Worth); Store(i); }
    }
}
