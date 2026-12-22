using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZPackage;
using Random = UnityEngine.Random;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Threading.Tasks;
using System.IO;

public class Level : MonoBehaviour
{
    public int SecIDX = 0;
    // public int SecTileIDx = 0;
    public List<LevelSection> Sections = new List<LevelSection>();
    public List<SectionData> SectionDatas = new List<SectionData>();
    public Player player; // Reference to the player's transform
    public Vector3 nextSpawnPosition; // Position to spawn the next tile
    bool HasNextSection => Sections.Count - 1 > SecIDX;
    List<AsyncOperationHandle> OperationHandles = new List<AsyncOperationHandle>();
    public Tile PlayerBeingTile;
    public SpeedUp speedUpPF;
    public Tile BaseTilePf;
    [NonSerialized]
    [HideInInspector]// It was serilized and become newOBJ when selecting in inspector
    BaseSection CurSection = null;
    public float HealthMultiplier = 1;
    public float DamageMultiplier = 1;
    public int LevelCoin = 10;
    public GameObject SectionsParent;
    [Tooltip("Look of this level. Empty uses the LevelSpawner's default theme.")]
    public LevelTheme Theme;
    public void Start()
    {
        nextSpawnPosition = transform.position;
        SpawnedTiles = new List<Tile>();
        player = Z.Player;
        ApplyTheme();
        // StartNewSection();
        CreateSectionParent();

        foreach (var item in SectionDatas)
        {
            LevelSection section = item.CreateMono();
            section.transform.SetParent(SectionsParent.transform);
            Sections.Add(section);
            // LevelObjects.Add(new LevelSection());
        }
        if (HealthMultiplier == 1)
        {
            HealthMultiplier = 1 + 0.05f * GameManager.Instance.Level;
        }
        if (DamageMultiplier == 1)
        {
            DamageMultiplier = 1 + 0.05f * GameManager.Instance.Level;
        }
        CoinManager.Instance.RandomInsCoin(this);
    }

    private void ApplyTheme()
    {
        if (!Theme) Theme = Z.LS.DefaultTheme;
        if (!Theme) return;
        Theme.Apply();
        new GameObject("Scenery").AddComponent<SceneryStreamer>().Init(this, Theme);
    }

    private void CreateSectionParent()
    {
        if (SectionsParent == null)
        {
            SectionsParent = new GameObject("Sections");
            SectionsParent.transform.parent = transform;
        }
    }

    // private LevelSection CreateAndGetSection(SectionData item)
    // {
    //     switch (item)
    //     {
    //         case item is SectionDataFight:
    //             FightSection section = new FightSection();
    //             section.levelTiles = item.levelTiles;
    //             section.LevelEnemies = item.LevelEnemies;
    //             return section;
    //         case SectionType.Collect: return new CollectSection();
    //         default: return new LevelSection();
    //     }
    // }

    public void Update()
    {
        TrackPlayerTile();
        // if (isNearEndofLand && CurSectionHasTile)
        if (CurSection == null && BaseTilePf != null)
        {
            bool isNearEndofLand = player.transform.position.z > nextSpawnPosition.z - 50;
            if (isNearEndofLand)
            {
                // Debug.Log("SS");
                SpawnTile(BaseTilePf);
            }
        }
        else if (CurSection != null)
        {
            CurSection.UpdateSection();
        }

    }

    /// <summary>
    /// The trigger at a tile's start is thin and low, so a high jump or a slow frame can miss it.
    /// Respawning and ending a section both need the real tile, so work it out from the position too.
    /// </summary>
    private void TrackPlayerTile()
    {
        float z = player.transform.position.z;
        for (int i = SpawnedTiles.Count - 1; i >= 0; i--)
        {
            Tile tile = SpawnedTiles[i];
            if (z >= tile.start.position.z && z < tile.end.position.z)
            {
                PlayerBeingTile = tile;
                return;
            }
        }
    }

    private void NextSection(object caller, EventArgs args)
    {
        CurSection.Oncomplete -= NextSection;
        if (HasNextSection)
        {
            SecIDX++;
            StartNewSection();
        }
        else
        {
            CurSection = null;
            //Todo Make it Wait Until
            // FunctionTimer.WaitAndCall(this, 2, () => { Z.GM.LevelComplete(this, 0); });
            LevelComplete();
            // Tile tile = SpawnTile(BaseTilePf);
            // tile.OnTileEnter += LevelComplete;

        }
    }

    private void LevelComplete()
    {
        Debug.Log("Waiting for End to LevelComplete");
        Vector3 finish = lastSpawnedTile.end.position + Vector3.back * 2f;
        TileDresser.PlaceFinishGate(finish, Theme, transform);
        float ztoTest = finish.z;
        FunctionTimer.WaitUntilAndCall(this, () => Z.Player.transform.position.z > ztoTest, () =>
        {
            TileDresser.PlayFinishEffect(finish, Theme, transform);
            Z.GM.LevelComplete(this, 0);
        });
    }

    public void StartNewSection()
    {
        // SecTileIDx = 0;
        BeforSectionTiles.Clear();
        BeforSectionTiles = new List<Tile>(SpawnedTiles);
        CurSection = Sections[SecIDX];
        if (SecIDX > 0)
        {
            BaseSection PrevSection = null;
            PrevSection = Sections[SecIDX - 1];
            if (PrevSection.SectionType == SectionType.Fight)
            {
                InsSpeedUp();
            }

            // Vector3 NearPlayerPos = GetNearPlayerPos(BeforSectionTiles);
        }
        else
        {
            InsSpeedUp();
        }
        if (Z.Player.GetState() == PlayerState.Wait)
        {
            Z.Player.ChangeState(PlayerState.Obs);
        }
        CurSection.StartSection(this);
        CurSection.Oncomplete += NextSection;
        Debug.Log("Start Section " + CurSection.SectionType + " " + CurSection.name);
        // print("Start Of From Level " + CurSection.SectionType + " " + CurSection.name);
    }

    private void InsSpeedUp()
    {
        Vector3 pos = player.transform.position + Vector3.forward * 10;
        pos.x = 0;
        SpeedUp sp = Instantiate(speedUpPF, pos, Quaternion.identity, transform);
        Destroy(sp.gameObject, 10);
    }

    public Tile lastSpawnedTile;
    public List<Tile> SpawnedTiles = new List<Tile>();
    public List<Tile> BeforSectionTiles = new List<Tile>();
    public Tile SpawnTile(Tile tilePrefab)
    {
        // Debug.Log("Insing " + tilePrefab.name);
        Transform parent = CurSection ? CurSection.transform : transform;
        Tile tile = Instantiate(tilePrefab, nextSpawnPosition, Quaternion.identity, parent);
        if (SpawnedTiles.Count > 0)
        {
            lastSpawnedTile.SetNextTile(tile);
            lastSpawnedTile.BeforeTile = SpawnedTiles[SpawnedTiles.Count - 1];
        }
        else if (BeforSectionTiles.Count > 0)
        {
            lastSpawnedTile.BeforeTile = BeforSectionTiles[BeforSectionTiles.Count - 1];
        }
        lastSpawnedTile = tile;
        SpawnedTiles.Add(tile);
        // nextSpawnPosition += spawnDistance;
        nextSpawnPosition = tile.end.position;
        TileDresser.Dress(tile, Theme, !(CurSection is FightSection));
        if (SpawnedTiles.Count > 8)
        {
            Destroy(SpawnedTiles[0].gameObject);
            SpawnedTiles.RemoveAt(0);
        }
        return tile;
    }

    internal void DestSelf()
    {
        for (int i = SpawnedTiles.Count - 1; i >= 0; i--)
        {
            Destroy(SpawnedTiles[i].gameObject, i);
        }

    }

    public async Task LoadAssets()
    {
        // BaseTilePf = Addressables.LoadAssetAsync<GameObject>("Assets/Prefabs/Tiles/0 BaseTile.prefab").WaitForCompletion().GetComponent<Tile>();
        // speedUpPF = Addressables.LoadAssetAsync<GameObject>("Assets/Prefabs/Obs/SpeedUpBig.prefab").WaitForCompletion().GetComponent<SpeedUp>();
        var operation = Addressables.LoadAssetAsync<GameObject>("Assets/Prefabs/Tiles/0 BaseTile.prefab");
        var operation2 = Addressables.LoadAssetAsync<GameObject>("Assets/Prefabs/Obs/SpeedUpBig.prefab");
        await operation.Task;
        await operation2.Task;
        BaseTilePf = operation.Task.Result.GetComponent<Tile>();
        speedUpPF = operation2.Task.Result.GetComponent<SpeedUp>();
    }

    internal async Task GenerateSections(int sectionCount)
    {
        Sections.Clear();

        Sections = GetRandomSectionInstances();
        foreach (var item in Sections)
        {
            await item.LoadNGenerateSelf();

        }
        // BaseSection beforeSectoin = null;
        // for (int i = 0; i < sectionCount; i++)
        // {
        //     BaseSection section = GetRandomSectionInstance(beforeSectoin);
        //     beforeSectoin = section;
        //     // BaseSection section = GetRandomSectionInstance();
        //     Debug.Log(i + " wait " + section);
        //     await section.LoadNGenerateSelf();
        //     // int SectionTileCount = 5;
        //     // for (int j = 0; j < SectionTileCount; j++)
        //     // {
        //     //     Tile Tile = AllTiles[Random.Range(0, AllTiles.Count)];
        //     //     section.levelTiles.Add(Tile);
        //     // }
        //     Sections.Add(section);
        //     // lvl.Sections.Add(section);
        // }
        // Debug.Log("Finish");
    }
    public List<LevelSection> GetRandomSectionInstances()
    {
        List<SectionType> WholeSectionType = Z.LS.SectionsPatternData[Random.Range(0, Z.LS.SectionsPatternData.Count)].sectionTypes;
        List<LevelSection> Sections = new List<LevelSection>();
        CreateSectionParent();
        for (int i = 0; i < WholeSectionType.Count; i++)
        {
            LevelSection section = GetNewSectionFromType(WholeSectionType[i]);
            Sections.Add(section);
            section.transform.SetParent(SectionsParent.transform);
        }
        return Sections;
    }

    private LevelSection GetNewSectionFromType(SectionType sectionType)
    {
        GameObject Section = new GameObject("Section");
        switch (sectionType)
        {
            case SectionType.Fight: return Section.AddComponent<FightSection>();
            case SectionType.Collect: return Section.AddComponent<CollectSection>();
            case SectionType.Obstacle: return Section.AddComponent<ObsSection>();
            case SectionType.Choose: return Section.AddComponent<ChooseSection>();
            case SectionType.BossFight: return Section.AddComponent<BossSection>();
            default: return Section.AddComponent<LevelSection>();
        }
    }

    public BaseSection GetRandomSectionInstance(BaseSection before)
    {
        GameObject Section = new GameObject("RandomLvl");
        float value = Random.value;
        if (value < 0.2f)
        {
            if (before is FightSection)
            {
                value = Random.value;
                if (value < 0.5f)
                {
                    return Section.AddComponent<CollectSection>();
                    // return new CollectSection();
                }
                else
                {
                    return Section.AddComponent<LevelSection>();
                    // return new LevelSection();
                }
            }
            return Section.AddComponent<FightSection>();
            // return new FightSection();
        }
        else if (value < 0.5f)
        {
            return Section.AddComponent<CollectSection>();
            // return new CollectSection();
        }
        else if (value < 0.8f)
        {
            return Section.AddComponent<ObsSection>();
            // return new ObsSection();
        }
        else
        {
            return Section.AddComponent<LevelSection>();
            // return new LevelSection();
        }
    }



    internal void NextNearPlayer()
    {
        TrackPlayerTile();
        int indexOfPLayerTile = SpawnedTiles.IndexOf(PlayerBeingTile);
        if (PlayerBeingTile.end.position.z < Z.Player.transform.position.z + 40)
        {
            indexOfPLayerTile++;
        }
        indexOfPLayerTile = Mathf.Clamp(indexOfPLayerTile, 0, SpawnedTiles.Count - 1);

        nextSpawnPosition = SpawnedTiles[indexOfPLayerTile].end.position;
        List<Tile> removeTiles = new List<Tile>();
        for (int i = 0; i < SpawnedTiles.Count; i++)
        {
            if (i > indexOfPLayerTile)
            {
                removeTiles.Add(SpawnedTiles[i]);
            }
        }
        foreach (var item in removeTiles)
        {
            SpawnedTiles.Remove(item);
            Destroy(item.gameObject);
        }
        // The tiles ahead are gone, so later code must not measure from one of them.
        lastSpawnedTile = SpawnedTiles[SpawnedTiles.Count - 1];
    }


    internal void NextNearPlayerOld()
    {
        nextSpawnPosition = PlayerBeingTile.end.position;
        List<Tile> removeTiles = new List<Tile>();
        foreach (var item in SpawnedTiles)
        {
            if (item != PlayerBeingTile)
            {
                removeTiles.Add(item);
            }
        }
        foreach (var item in removeTiles)
        {
            SpawnedTiles.Remove(item);
            Destroy(item.gameObject);
        }
    }

    // internal Tile GetEnteringTile(LevelSection section)
    // {
    //     section.transform
    // }

    // List<Type> AvailAbleSection = new List<Type>()
    //         {
    //             typeof(FightSection)
    //             ,typeof(CollectSection)
    //             ,typeof(LevelSection)
    //             // ,new BossSection()
    //         };
}
