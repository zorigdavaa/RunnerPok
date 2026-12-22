using System.Collections.Generic;
using UnityEngine;
using ZPackage;

/// <summary>
/// Road whose obstacles are placed by rule. A safe path is drawn first, moving at most one lane between rows,
/// and only the lanes beside it are blocked. Coins mark the path.
/// </summary>
public class WovenSection : LevelSection
{
    const float LaneWidth = 5f;
    const float RowSpacing = 50f / 3f; // three rows on each 50 m tile
    const float FirstRow = 9f;
    const int CoinsPerGap = 5;

    LevelBook book;
    System.Random random;
    List<LevelBook.Obstacle> laneObstacles, wideObstacles;
    int tilesLeft, safeLane, rowsSinceWide;
    float difficulty;
    bool rich, powerUpPlaced;

    public void Init(LevelBook book, int seed, int tiles, List<LevelBook.Obstacle> lane, List<LevelBook.Obstacle> wide, float difficulty, bool rich)
    {
        this.book = book;
        this.difficulty = difficulty;
        this.rich = rich;
        random = new System.Random(seed);
        tilesLeft = tiles;
        laneObstacles = lane;
        wideObstacles = wide;
    }

    public override void UpdateSection()
    {
        if (curLevel.player.transform.position.z <= curLevel.nextSpawnPosition.z - Z.TileDistance) return;
        if (tilesLeft-- <= 0)
        {
            EndSection();
            return;
        }
        Fill(curLevel.SpawnTile(book.baseTile));
    }

    void Fill(Tile tile)
    {
        float length = tile.end.position.z - tile.start.position.z;
        for (float z = FirstRow; z < length; z += RowSpacing)
        {
            int before = safeLane;
            safeLane = Mathf.Clamp(safeLane + random.Next(-1, 2), -1, 1);
            Coins(tile, z - RowSpacing + 4f, z + 1f, before, safeLane);
            Row(tile, z);
        }
    }

    void Row(Tile tile, float z)
    {
        rowsSinceWide++;
        bool wide = wideObstacles.Count > 0 && rowsSinceWide > 2 && random.NextDouble() < 0.25 + difficulty * 0.08;
        if (wide)
        {
            rowsSinceWide = 0;
            Place(wideObstacles[random.Next(wideObstacles.Count)].prefab, tile, 0, z);
            return;
        }
        double blocked = rich ? 0.45 : 0.45 + difficulty * 0.11;
        LevelBook.Obstacle kind = laneObstacles[random.Next(laneObstacles.Count)];
        for (int lane = -1; lane <= 1; lane++)
        {
            if (lane != safeLane && random.NextDouble() < blocked) Place(kind.prefab, tile, lane, z);
        }
        if (!powerUpPlaced && random.NextDouble() < 0.3)
        {
            powerUpPlaced = true;
            Place(book.powerUps[random.Next(book.powerUps.Count)], tile, safeLane, z + 5f, 1.3f);
        }
    }

    void Coins(Tile tile, float from, float to, int laneFrom, int laneTo)
    {
        for (int i = 0; i < CoinsPerGap; i++)
        {
            float t = i / (CoinsPerGap - 1f);
            float z = Mathf.Lerp(from, to, t);
            if (z < 1f) continue;
            float lane = Mathf.Lerp(laneFrom, laneTo, Mathf.SmoothStep(0, 1, t));
            Place(book.coin, tile, lane, z, 1f);
            if (!rich) continue;
            Place(book.coin, tile, lane - 0.26f, z, 1f);
            Place(book.coin, tile, lane + 0.26f, z, 1f);
        }
    }

    static void Place(GameObject prefab, Tile tile, float lane, float z, float height = 0)
    {
        Vector3 at = tile.start.position + new Vector3(lane * LaneWidth, height, z);
        Instantiate(prefab, at, prefab.transform.rotation, tile.transform);
    }
}
