using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using ZPackage.Utility;
using Random = UnityEngine.Random;

namespace ZPackage
{
    public class LevelSpawner : GenericSingleton<LevelSpawner>
    {
        public List<Level> Levels;
        public Level LastInstLvl;
        public LevelTheme DefaultTheme;
        [Tooltip("What generated levels are made of, once the hand-made ones are finished.")]
        public LevelBook Book;
        Vector3 pos = Vector3.zero;
        public List<Tile> AllTiles;
        public bool IsLevelReady = false;
        void Start()
        {
            GameManager.Instance.OnGamePlay += OnGamePlay;
            Destroy(transform.GetChild(0).gameObject, 10);
            // if (LastInstLvl)
            // {
            //     pos = LastInstLvl.nextSpawnPosition;
            //     LastInstLvl.DestSelf();
            // }
            // for (int i = 0; i < 5; i++)
            // {
            //     SpawnTile(0);
            // }
            int lvlIndex = GameManager.Instance.Level - 1;
            // SpawnLevel(Levels[0]);
            if (lvlIndex < Levels.Count)
            {
                LastInstLvl = SpawnLevel(Levels[lvlIndex]);
            }
            else
            {
                // Level level = GenerateLevel();
                LastInstLvl = LevelGenerator.Create(Book, GameManager.Instance.Level, Levels.Count, transform);
            }
            IsLevelReady = true;
        }

        private void OnGamePlay(object sender, EventArgs e)
        {

            StartCoroutine(WaitAndStartCor());
            IEnumerator WaitAndStartCor()
            {
                // Debug.Log("WaitAndStartCor");
                yield return new WaitUntil(() => IsLevelReady == true);
                LastInstLvl.StartNewSection();
            }
        }

        /// <summary>Replaces the level that is waiting in the menu, before the run has started.</summary>
        public void Swap(Func<Transform, Level> build)
        {
            IsLevelReady = false;
            StartCoroutine(LocalCoroutine());
            IEnumerator LocalCoroutine()
            {
                Level old = LastInstLvl;
                Vector3 at = old && old.PlayerBeingTile ? old.PlayerBeingTile.start.position : pos;
                LastInstLvl = build(transform);
                LastInstLvl.transform.position = at;
                foreach (var scenery in FindObjectsByType<SceneryStreamer>(FindObjectsSortMode.None)) Destroy(scenery.gameObject);
                // the new road needs a moment to appear before the old one goes
                yield return null;
                yield return null;
                if (old) Destroy(old.gameObject);
                IsLevelReady = true;
            }
        }

        private Level SpawnLevel(Level level)
        {
            // if (LastInstLvl)
            // {
            //     pos = LastInstLvl.nextSpawnPosition;
            //     LastInstLvl.DestSelf();
            // }
            return Instantiate(level, pos, Quaternion.identity, transform);
        }
    }
}
public enum SpawnTileType
{
    None, Random, Jump
}

