using System.Collections.Generic;
using UnityEngine;
using ZPackage;

/// <summary>
/// Places islands and clouds beside the road ahead of the player and recycles them once passed.
/// Kept apart from the tiles, so scenery does not pop when a section replaces the tiles ahead.
/// </summary>
public class SceneryStreamer : MonoBehaviour
{
    const float Spacing = 34f;
    const float CloudSpacing = 70f;
    const float ViewDistance = 260f;
    const float SeaLevel = -7.2f;

    class Item { public GameObject Obj; public int Prefab; public float Z; }

    LevelTheme theme;
    Level level;
    Transform air;
    int nextIsland;
    int nextCloud;
    readonly List<Item> live = new List<Item>();
    readonly Dictionary<int, Stack<GameObject>> pool = new Dictionary<int, Stack<GameObject>>();

    public void Init(Level owner, LevelTheme levelTheme)
    {
        level = owner;
        theme = levelTheme;
        float z = Z.Player ? Z.Player.transform.position.z : 0;
        if (theme.air) air = Instantiate(theme.air, transform).transform;
        nextIsland = Mathf.FloorToInt(z / Spacing);
        nextCloud = Mathf.FloorToInt(z / CloudSpacing);
    }

    void Update()
    {
        if (!theme || !level || !Z.Player) return;
        float playerZ = Z.Player.transform.position.z;
        if (air) air.position = Z.Player.transform.position + new Vector3(0, 6, 22);
        // Only go as far as the road is known, because tiles can shift it sideways.
        float limit = Mathf.Min(playerZ + ViewDistance, Mathf.Max(level.nextSpawnPosition.z, playerZ + 60f));

        while (theme.islands.Count > 0 && nextIsland * Spacing < limit)
        {
            SpawnIsland(nextIsland, -1);
            SpawnIsland(nextIsland, 1);
            nextIsland++;
        }
        while (theme.cloud && nextCloud * CloudSpacing < playerZ + ViewDistance)
        {
            System.Random rng = new System.Random(nextCloud * 7919 + 13);
            float side = nextCloud % 2 == 0 ? 1 : -1;
            Vector3 pos = new Vector3(side * Range(rng, 55, 130), Range(rng, 30, 52), nextCloud * CloudSpacing);
            Spawn(-1, theme.cloud, pos, Range(rng, -15, 15), Range(rng, 1.1f, 2.2f));
            nextCloud++;
        }
        for (int i = live.Count - 1; i >= 0; i--)
        {
            if (live[i].Z > playerZ - 45f) continue;
            live[i].Obj.SetActive(false);
            GetPool(live[i].Prefab).Push(live[i].Obj);
            live.RemoveAt(i);
        }
    }

    void SpawnIsland(int index, int side)
    {
        System.Random rng = new System.Random(index * 7349 + side * 101);
        if (rng.NextDouble() < 0.18) return; // leave some open sea
        int prefab = rng.Next(theme.islands.Count);
        float z = index * Spacing + Range(rng, -9, 9);
        float distance = rng.NextDouble() < 0.6 ? Range(rng, 27, 42) : Range(rng, 48, 85);
        Vector3 pos = new Vector3(RoadCenterAt(z) + side * distance, SeaLevel, z);
        Spawn(prefab, theme.islands[prefab], pos, Range(rng, 0, 360), Range(rng, 0.85f, 1.25f));
    }

    float RoadCenterAt(float z)
    {
        foreach (Tile tile in level.SpawnedTiles)
        {
            if (!tile) continue;
            Vector3 a = tile.start.position, b = tile.end.position;
            if (z >= a.z && z < b.z) return Mathf.Lerp(a.x, b.x, Mathf.InverseLerp(a.z, b.z, z));
        }
        return level.nextSpawnPosition.x;
    }

    void Spawn(int key, GameObject prefab, Vector3 pos, float yaw, float scale)
    {
        Stack<GameObject> free = GetPool(key);
        GameObject obj = free.Count > 0 ? free.Pop() : Instantiate(prefab, transform);
        obj.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        obj.transform.localScale = Vector3.one * scale;
        obj.SetActive(true);
        live.Add(new Item { Obj = obj, Prefab = key, Z = pos.z });
    }

    Stack<GameObject> GetPool(int key)
    {
        if (!pool.TryGetValue(key, out Stack<GameObject> stack)) pool[key] = stack = new Stack<GameObject>();
        return stack;
    }

    static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
}
