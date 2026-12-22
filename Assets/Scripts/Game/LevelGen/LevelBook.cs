using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Everything a generated level can be made of.</summary>
[CreateAssetMenu(fileName = "LevelBook", menuName = "ScriptableObjects/Level Book")]
public class LevelBook : ScriptableObject
{
    [Serializable]
    public class RunTile
    {
        public Tile tile;
        [Range(1, 5)] public int difficulty = 1;
        public LevelTheme theme;
        [Tooltip("Has jump pads. Two of these never follow each other.")]
        public bool jump;
    }

    [Serializable]
    public class Foe
    {
        public Enemy prefab;
        public int fromLevel = 1;
        [Tooltip("How much of a wave's budget it uses.")]
        public int cost = 1;
    }

    [Serializable]
    public class Place
    {
        public LevelTheme theme;
        public string title;
    }

    /// <summary>An obstacle for woven road: either it fills one lane, or it spans the road and is passed by timing.</summary>
    [Serializable]
    public class Obstacle
    {
        public GameObject prefab;
        [Range(1, 5)] public int difficulty = 1;
        public bool spansRoad;
    }

    [Header("Road")]
    public Tile baseTile;
    public SpeedUp speedUp;
    public SecDataChoose skillChoice;
    public List<RunTile> runTiles = new List<RunTile>();
    [Header("Woven road")]
    public List<Obstacle> obstacles = new List<Obstacle>();
    public GameObject coin;
    public List<GameObject> powerUps = new List<GameObject>();
    [Header("Fights")]
    public List<Foe> foes = new List<Foe>();
    public List<Enemy> bosses = new List<Enemy>();
    [Header("Looks")]
    public List<Place> places = new List<Place>();
}
