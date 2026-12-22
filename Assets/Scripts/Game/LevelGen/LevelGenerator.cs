using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum LevelFlavor { Journey, Gauntlet, Horde, Treasure, Duel }

/// <summary>
/// Builds the levels after the hand-made ones. The same level number always gives the same level, so a retry is fair.
/// A level is planned as a rhythm (run, fight, breathe, boss), then each part is filled to match the level's difficulty.
/// </summary>
public class LevelGenerator
{
    const int BigCost = 4;
    const int CycleLength = 5; // every fifth generated level is a duel with two bosses

    readonly LevelBook book;
    readonly int number, step;
    readonly System.Random random;
    readonly HashSet<Tile> used = new HashSet<Tile>();
    Transform parent;
    LevelTheme theme;
    bool lastWasJump;

    LevelGenerator(LevelBook book, int number, int handMade)
    {
        this.book = book;
        this.number = number;
        step = Mathf.Max(0, number - handMade - 1);
        random = new System.Random(number * 7919);
    }

    public static Level Create(LevelBook book, int number, int handMade, Transform spawner)
    {
        return new LevelGenerator(book, number, handMade).Build(spawner);
    }

    /// <summary>The name shown in the menu.</summary>
    public static string TitleOf(LevelBook book, int number, int handMade)
    {
        var generator = new LevelGenerator(book, number, handMade);
        return Title(generator.Place.title, generator.Flavor());
    }

    Level Build(Transform spawner)
    {
        LevelFlavor flavor = Flavor();
        theme = Place.theme;

        var level = new GameObject($"Level {number} {Title(Place.title, flavor)}").AddComponent<Level>();
        level.transform.SetParent(spawner);
        level.BaseTilePf = book.baseTile;
        level.speedUpPF = book.speedUp;
        level.Theme = theme;
        level.SectionsParent = new GameObject("Sections");
        level.SectionsParent.transform.SetParent(level.transform);
        parent = level.SectionsParent.transform;

        level.Sections = Plan(flavor);
        return level;
    }

    static string Title(string place, LevelFlavor flavor) => flavor switch
    {
        LevelFlavor.Gauntlet => place + " Gauntlet",
        LevelFlavor.Horde => place + " Horde",
        LevelFlavor.Treasure => place + " Treasure",
        LevelFlavor.Duel => place + " Duel",
        _ => place
    };

    /// <summary>Each cycle uses every flavor once, in its own order, and ends on the duel.</summary>
    LevelFlavor Flavor()
    {
        int at = step % CycleLength;
        if (at == CycleLength - 1) return LevelFlavor.Duel;
        var order = new List<LevelFlavor> { LevelFlavor.Journey, LevelFlavor.Gauntlet, LevelFlavor.Horde, LevelFlavor.Treasure };
        Shuffle(order, new System.Random(step / CycleLength + 31));
        return order[at];
    }

    // Both go through their list in order, shifted a little each cycle: neighbours differ and cycles do not repeat.
    LevelBook.Place Place => book.places[(step + step / CycleLength * 2) % book.places.Count];
    int BossIndex => step + step / CycleLength;

    List<LevelSection> Plan(LevelFlavor flavor)
    {
        var plan = new List<LevelSection> { Choice() };
        int longer = number >= 12 ? 1 : 0;
        switch (flavor)
        {
            case LevelFlavor.Gauntlet:
                plan.Add(Run(2));
                plan.Add(Weave(2 + longer));
                plan.Add(Fight(1));
                plan.Add(Choice());
                plan.Add(Run(2 + longer));
                plan.Add(Weave(2));
                break;
            case LevelFlavor.Horde:
                plan.Add(Run(1));
                plan.Add(Fight(2));
                plan.Add(Choice());
                plan.Add(Weave(2));
                plan.Add(Fight(2 + longer));
                plan.Add(Choice());
                plan.Add(Run(1));
                break;
            case LevelFlavor.Treasure:
                plan.Add(Weave(3, true));
                plan.Add(Fight(1));
                plan.Add(Choice());
                plan.Add(Run(2));
                plan.Add(Weave(3 + longer, true));
                break;
            case LevelFlavor.Duel:
                plan.Add(Run(2));
                plan.Add(Fight(1 + longer));
                plan.Add(Choice());
                plan.Add(Weave(2));
                plan.Add(Choice());
                break;
            default:
                plan.Add(Run(1));
                plan.Add(Weave(2));
                plan.Add(Fight(1));
                plan.Add(Run(2));
                plan.Add(Choice());
                plan.Add(Fight(2));
                plan.Add(Run(1 + longer));
                break;
        }
        plan.Add(Boss(flavor == LevelFlavor.Duel));
        return plan;
    }

    // ---------- sections ----------

    T Section<T>(string name) where T : LevelSection
    {
        var section = new GameObject(name).AddComponent<T>();
        section.transform.SetParent(parent);
        return section;
    }

    LevelSection Choice()
    {
        LevelSection section = book.skillChoice.CreateMono();
        section.transform.SetParent(parent);
        return section;
    }

    LevelSection Run(int tiles)
    {
        var section = Section<LevelSection>("Run");
        for (int i = 0; i < tiles; i++) section.levelTiles.Add(PickTile());
        return section;
    }

    /// <summary>How hard the road should be, from easy (1) up to the hardest pieces (5).</summary>
    float RoadDifficulty => Mathf.Lerp(1.8f, 4.5f, step / 16f);

    Tile PickTile()
    {
        List<LevelBook.RunTile> open = book.runTiles.FindAll(x => !used.Contains(x.tile) && !(lastWasJump && x.jump));
        if (open.Count == 0)
        {
            used.Clear();
            open = book.runTiles.FindAll(x => !(lastWasJump && x.jump));
        }
        LevelBook.RunTile picked = Weighted(open, x =>
        {
            float fit = Mathf.Max(0.05f, 1.6f - Mathf.Abs(x.difficulty - RoadDifficulty));
            return x.theme == theme ? fit * 2f : fit; // pieces made for this look come up more often
        });
        used.Add(picked.tile);
        lastWasJump = picked.jump;
        return picked.tile;
    }

    LevelSection Weave(int tiles, bool rich = false)
    {
        lastWasJump = false;
        var section = Section<WovenSection>(rich ? "Treasure Road" : "Woven Road");
        List<LevelBook.Obstacle> open = book.obstacles.FindAll(x => x.difficulty <= RoadDifficulty + 0.6f);
        var lane = open.FindAll(x => !x.spansRoad);
        var across = open.FindAll(x => x.spansRoad);
        Shuffle(lane, random);
        Shuffle(across, random);
        // two or three kinds per road, so each one has a character of its own
        section.Init(book, random.Next(), tiles, lane.Take(2).ToList(), across.Take(1).ToList(), RoadDifficulty, rich);
        return section;
    }

    LevelSection Fight(int waves)
    {
        lastWasJump = false;
        var section = Section<FightSection>("Fight");
        for (int i = 0; i < waves; i++) section.LevelEnemies.Add(Wave(i));
        return section;
    }

    EnemyWave Wave(int index)
    {
        const int least = 2;
        int most = Difficulty.WaveSize(number);
        int budget = Mathf.Min(13, 5 + step / 3 + index);
        int bigOnes = number < 20 ? 1 : 2; // the toughest kind makes a fight long, so it stays rare
        var kinds = book.foes.FindAll(x => x.fromLevel <= number);
        Shuffle(kinds, random);
        kinds = kinds.Take(3).OrderBy(x => x.cost).ToList(); // a wave is a team of a few kinds, not one of everything
        var wave = new EnemyWave();
        while (wave.EnemyPF.Count < most)
        {
            var affordable = kinds.FindAll(x => x.cost <= budget && (x.cost < BigCost || bigOnes > 0));
            if (affordable.Count == 0)
            {
                if (wave.EnemyPF.Count >= least) break;
                affordable = kinds.GetRange(0, 1);
            }
            LevelBook.Foe foe = affordable[random.Next(affordable.Count)];
            wave.EnemyPF.Add(foe.prefab);
            budget -= foe.cost;
            if (foe.cost >= BigCost) bigOnes--;
        }
        return wave;
    }

    LevelSection Boss(bool duel)
    {
        var section = Section<BossSection>(duel ? "Boss Duel" : "Boss");
        section.levelTiles.Add(book.baseTile);
        section.Boss = new EnemyWave();
        section.Boss.EnemyPF.Add(book.bosses[BossIndex % book.bosses.Count]);
        if (duel)
        {
            section.Boss.EnemyPF.Add(book.bosses[(BossIndex + 2) % book.bosses.Count]);
            section.HealthShare = 0.6f;
        }
        else if (number >= 10)
        {
            var helpers = new EnemyWave();
            Enemy helper = book.foes[random.Next(2)].prefab;
            for (int i = 0; i < (number >= 18 ? 2 : 1); i++) helpers.EnemyPF.Add(helper);
            section.LevelEnemies.Add(helpers);
        }
        return section;
    }

    // ---------- chance ----------

    T Weighted<T>(List<T> list, Func<T, float> weight)
    {
        double roll = random.NextDouble() * list.Sum(weight);
        foreach (T item in list)
        {
            roll -= weight(item);
            if (roll <= 0) return item;
        }
        return list[list.Count - 1];
    }

    static void Shuffle<T>(List<T> list, System.Random random)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int other = random.Next(i + 1);
            (list[i], list[other]) = (list[other], list[i]);
        }
    }
}
