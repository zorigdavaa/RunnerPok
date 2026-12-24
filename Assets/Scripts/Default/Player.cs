using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZPackage;
using ZPackage.Helper;
using Random = UnityEngine.Random;
using UnityEngine.Pool;
using ZPackage.Utility;
using System.Linq;
using Unity.Cinemachine;
// using Cinemachine;

public class Player : Character, IItemEquipper
{
    public PlayerMovement Movement;
    [SerializeField] AnimationController animationController;
    ObjectPool<Shuriken> Pool;
    CameraController cameraController;
    SoundManager soundManager;
    [SerializeField] Transform rightFoot;
    [SerializeField] Transform leftFoot;
    [SerializeField] Transform head;
    [SerializeField] Transform chest;
    [SerializeField] Transform hand;
    // public Shuriken Shuriken;
    public List<CinemachineCamera> cameras;
    int currentCameraIndex = 0;
    int OldCameraIndex = -1;
    CinemachineCamera currentCamera;
    PlayerState State = PlayerState.None;
    public ItemData DefaultShuriken;

    #region BearintItems
    private Dictionary<WhereSlot, EquipData> equippedItems = new Dictionary<WhereSlot, EquipData>();

    public void EquipItem(ItemInstanceUI item)
    {
        if (item == null) return;

        WhereSlot slot = item.data.Where;

        // Unequip the existing item if there's one
        if (equippedItems.TryGetValue(slot, out var oldEntry))
        {
            UnequipItem(oldEntry.item);
        }

        // Instantiate and equip the new item
        EquipData data = new EquipData();
        data.item = item;
        data.InstantiatedObjects = item.InstantiateNeededItem(this);
        equippedItems[slot] = data;

        // Debug.Log($"Equipped {item.data.name} in {slot}");
    }

    public void UnequipItem(ItemInstanceUI item)
    {
        if (item == null) return;

        WhereSlot slot = item.data.Where;
        if (equippedItems.TryGetValue(slot, out var entry))
        {
            equippedItems.Remove(slot);

            // Destroy instantiated objects

            foreach (var obj in entry.InstantiatedObjects)
            {
                Destroy(obj);
            }


            // Debug.Log($"Unequipped {item.data.name} from {slot}");
        }
    }

    public ItemInstanceUI GetEquippedItem(WhereSlot slot)
    {
        return equippedItems.TryGetValue(slot, out var entry) ? entry.item : null;
    }
    #endregion

    public EventHandler<PlayerState> OnStateChanged;
    public Coin CoinPF;
    public Transform ForwardTransForm;
    [SerializeField] List<BaseSkill> skills;
    public EventHandler<List<Shuriken>> OnShoot;

    // Start is called before the first frame update
    void Start()
    {
        currentCamera = cameras[currentCameraIndex];
        Movement = GetComponent<PlayerMovement>();
        Movement.SetSpeed(1);
        // animationController.OnSpearShoot += SpearShoot;
        soundManager = FindFirstObjectByType<SoundManager>();
        // cameraController = FindObjectOfType<CameraController>();
        GameManager.Instance.GameOverEvent += OnGameOver;
        GameManager.Instance.OnGamePlay += OnGamePlay;
        GameManager.Instance.LevelCompleted += OnGameOver;

        animationController.OnAttackEvent += AttackProjectile;
        ChangeState(PlayerState.Wait);
        gameObject.AddComponent<PlayerFeel>();
    }
    Action UpdateAction = null;
    private void Update()
    {
        ForwardTransForm.position = new Vector3(0, 0, transform.position.z);

        // if (Input.GetKeyDown(KeyCode.A))
        // {
        //     StartThrow(true);
        // }
        // if (Input.GetMouseButtonUp(0))
        // {
        //     if (GetState() == PlayerState.Obs && Movement.IsGrounded())
        //     {
        //         Movement.Jump();
        //     }
        // }
        UpdateAction?.Invoke();
        if (IsUp && !Movement.TouchOnUI && State == PlayerState.Fight)
        {
            OnOffhandItemInvoke(this, EventArgs.Empty);
            // if (GetEquippedItem(WhereSlot.OtherHand))
            // {

            // }
            // else
            // {
            //     Debug.Log("Off Hand Item NUll");
            // }
        }
        // if (Input.GetKeyDown(KeyCode.S))
        // {
        //     Movement.Slide();
        // }
    }

    private void FixedUpdate()
    {
        Movement.PlayerControl();
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.GetComponent<ICollisionAction>() != null)
        {
            other.gameObject.GetComponent<ICollisionAction>().CollisionAction(this);
        }
        else if (other.gameObject.CompareTag("Respawn"))
        {
            Respawn();
        }
    }
    Coroutine respawnCor;
    private void Respawn()
    {
        if (respawnCor == null)
        {
            respawnCor = StartCoroutine(LocalCoroutine());
        }
        IEnumerator LocalCoroutine()
        {
            PlayerFeel.Splash(transform.position);
            Movement.StopMoving(); // sink here instead of flying on over the next tiles
            yield return new WaitForSeconds(1);
            transform.position = Z.LS.LastInstLvl.PlayerBeingTile.start.position + Vector3.up * 3;
            Movement.StopMoving();
            respawnCor = null;
            FallPenalty();
        }
    }

    public override void TakeDamage(float amount)
    {
        float before = Stats.Health.GetPercent();
        base.TakeDamage(amount);
        PlayerFeel.Hurt(before - Stats.Health.GetPercent());
    }
    public override void TakeDamage(DamageData data)
    {
        float before = Stats.Health.GetPercent();
        base.TakeDamage(data);
        PlayerFeel.Hurt(before - Stats.Health.GetPercent());
    }

    const float FallHealthLoss = 0.15f;
    /// <summary>Falling into the ocean costs a flat share of max health; shields and dashes don't block it.</summary>
    private void FallPenalty()
    {
        if (!IsAlive) return;
        PlayerFeel.Hurt(FallHealthLoss);
        Stats.Health.AddValue(-Stats.Health.GetMax() * FallHealthLoss);
        if (Stats.Health.GetValue() <= 0)
        {
            Die();
        }
        healthBar.FillHealthBar(Stats.Health.GetPercent());
    }

    void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.GetComponent<ICollisionAction>() != null)
        {
            other.gameObject.GetComponent<ICollisionAction>().CollisionAction(this);
        }
    }

    public Vector2 FindNearestCenterOffset(List<Vector2> ToFindPoints)
    {
        Vector2 nearestPoint = ToFindPoints[0];
        Vector2 center = new Vector2(2, 2);
        float nearestDistance = Vector2.Distance(center, nearestPoint);

        foreach (Vector2 point in ToFindPoints)
        {
            float distance = Vector2.Distance(center, point);
            if (distance < nearestDistance)
            {
                nearestPoint = point;
                nearestDistance = distance;
            }
        }

        return center - nearestPoint;
    }

    private void FindNearestEnemy()
    {
        float shortest = 100;
        Transform nearest = null;
        foreach (var item in Physics.OverlapSphere(transform.position, 10, 1 << 3))
        {
            float Distance = Vector3.Distance(transform.position, item.transform.position);
            if (shortest > Distance)
            {
                nearest = item.transform;
                shortest = Distance;
            }
        }
    }
    public void ChangeCamera(int index)
    {
        OldCameraIndex = currentCameraIndex;
        if (currentCameraIndex != index)
        {
            currentCamera.Priority = 0;
            currentCamera = cameras[index];
            currentCamera.Priority = 1;
            currentCameraIndex = index;

        }
    }
    private void InitHandPool()
    {
        Pool = new ObjectPool<Shuriken>(() =>
        {
            Shuriken shuriken;

            if (GetEquippedItem(WhereSlot.Hand))
            {

                shuriken = Instantiate(GetEquippedItem(WhereSlot.Hand).data.pf, transform.position, Quaternion.identity, transform.parent).GetComponent<Shuriken>();
                shuriken.SetInstance(GetEquippedItem(WhereSlot.Hand));
            }
            else
            {
                shuriken = Instantiate(DefaultShuriken.pf, transform.position, Quaternion.identity, transform.parent).GetComponent<Shuriken>();
                shuriken.SetDamage();
            }
            shuriken.Pool = Pool;
            return shuriken;
            // return new GameObject();
        }, (s) =>
        {
            FollowPlayerFrame(s);
            s.transform.position = transform.position + new Vector3(0, 1, 0);
            s.GetFrompool();
        }, (s) =>
        {
            // release
            s.GotoPool();
        });
    }
    /// <summary>
    /// Fights ride along on a moving parent. A pooled projectile first made while running has no parent,
    /// so without this it falls behind the enemies when a fight reuses it, and never hits.
    /// </summary>
    private void FollowPlayerFrame(Shuriken shuriken)
    {
        if (shuriken.transform.parent != transform.parent)
        {
            shuriken.transform.SetParent(transform.parent, true);
        }
    }
    ObjectPool<Shuriken> OffHandPool;
    private void InitOffHandPool()
    {

        GameObject throwObj =
            GetEquippedItem(WhereSlot.OtherHand) != null ? GetEquippedItem(WhereSlot.OtherHand).data.pf : DefaultShuriken.pf;
        OffHandPool = new ObjectPool<Shuriken>(() =>
        {
            Shuriken spear = Instantiate(throwObj, transform.position, Quaternion.identity, transform.parent).GetComponent<Shuriken>();
            spear.Pool = OffHandPool;
            if (GetEquippedItem(WhereSlot.OtherHand) != null)
            {

                spear.SetInstance(GetEquippedItem(WhereSlot.OtherHand));
            }
            else
            {
                spear.SetDamage();
            }
            return spear;
            // return new GameObject();
        }, (s) =>
        {
            FollowPlayerFrame(s);
            s.transform.position = transform.position + new Vector3(0, 1, 0);
            s.GetFrompool();
        }, (s) =>
        {
            // release
            s.GotoPool();
        });
    }
    public override void Die()
    {
        if (PlayerCombat.For(this).TryRevive()) return;
        SendDeath();
        rb.isKinematic = true;
        GameManager.Instance.GameOver(this, EventArgs.Empty);
        Movement.SetSpeed(0);
        Movement.SetMovementState(Movement.deadState);
        // animationController.Die();
    }

    /// <summary>Where in the level the run ended, so the dashboard shows which part is too hard.</summary>
    private void SendDeath()
    {
        if (GameManager.Instance.State == GameState.GameOver || HordeMode.Active) return;
        Level level = Z.LS.LastInstLvl;
        if (!level || level.SecIDX >= level.Sections.Count) return;
        // SectionType is None for plain running and for bosses, so use the class: Run, Obs, Fight, Boss, Collect...
        string part = level.Sections[level.SecIDX].GetType().Name.Replace("LevelSection", "Run").Replace("Section", "");
        Analytics.DesignValue(level.SecIDX + 1, "run", "died", part);
    }

    private void OnGamePlay(object sender, EventArgs e)
    {
        // Movement.SetSpeed(1);
        // Movement.SetControlAble(true); 
        Movement.SetControlType(ZControlType.TwoSide);
        // SubscribeWeaponEvents();
        InitHandPool();
        InitOffHandPool();
    }

    private void SubscribeWeaponEvents()
    {
        if (GetEquippedItem(WhereSlot.OtherHand))
        {
            OffHandItemUI offHandItemInstance = (OffHandItemUI)GetEquippedItem(WhereSlot.OtherHand);
            offHandItemInstance.OnOffHandItem += OnOffhandItemInvoke;
        }
    }

    private void OnOffhandItemInvoke(object sender, EventArgs e)
    {
        // Instantiate(OffHandItem.pf, transform.position, Quaternion.identity);
        OffHandPool.Get();
    }

    bool skipLeftSlot;
    private void AttackProjectile(object sender, EventArgs e)
    {
        int projCount = Stats.AddProjCount.GetValue();
        projCount = Mathf.Clamp(projCount, 1, 10);
        List<Shuriken> shurikens = new List<Shuriken>();
        // Lay the fan out for an odd number, so one projectile always flies straight ahead.
        // An even count leaves one outer slot empty, on alternating sides from throw to throw.
        bool isEven = projCount % 2 == 0;
        int slots = isEven ? projCount + 1 : projCount;
        int firstSlot = isEven && skipLeftSlot ? 1 : 0;
        skipLeftSlot = !skipLeftSlot;
        float maxAngle = 5f * slots;
        for (int i = 0; i < projCount; i++)
        {
            float angle = Mathf.Lerp(-maxAngle, maxAngle, slots == 1 ? 0.5f : (float)(i + firstSlot) / (slots - 1));
            Quaternion rotation = Quaternion.Euler(0, angle, 0);
            Shuriken shuriken = Pool.Get();
            shuriken.transform.rotation = rotation;

            shuriken.OnShoot(this);
            shurikens.Add(shuriken);
        }

        OnShoot?.Invoke(Pool, shurikens);
    }
    public void ChangeState(PlayerState _state)
    {
        if (State != _state)
        {
            Movement.StopMoving();
            if (_state == PlayerState.Wait)
            {
                StartThrow(false);
                ChangeCamera(0);
                Movement.UseParentedMovement(false);
                // Movement.SetControlAble(false);
                Movement.SetControlType(ZControlType.None);
                UpdateAction = null;
                healthBar.gameObject.SetActive(false);
            }
            else if (_state == PlayerState.Obs)
            {
                StartThrow(false);
                ChangeCamera(1);
                Movement.UseParentedMovement(false);
                // Movement.SetControlAble(true);
                Movement.SetControlType(ZControlType.TwoSide);
                UpdateAction = CollectUpdate;
                healthBar.gameObject.SetActive(true);
            }
            else if (_state == PlayerState.Fight)
            {
                StartThrow(true);
                ChangeCamera(2);
                Movement.UseParentedMovement(true);
                // Movement.SetControlAble(true);
                Movement.SetControlType(ZControlType.FourSide);
                Movement.ChildModelRotZero();
                UpdateAction = FightUpdate;
                OffHandItem = (OffHandItemUI)GetEquippedItem(WhereSlot.OtherHand);
                healthBar.gameObject.SetActive(true);
            }
            else if (_state == PlayerState.Collect)
            {
                StartThrow(false);
                ChangeCamera(1);
                Movement.UseParentedMovement(true);
                // Movement.SetControlAble(true);
                Movement.SetControlType(ZControlType.TwoSide);
                UpdateAction = CollectUpdate;
            }
            State = _state;
            OnStateChanged?.Invoke(this, State);
        }
    }
    public PlayerState GetState()
    {
        return State;
    }
    public void CollectUpdate()
    {
        if (Physics.SphereCast(transform.position + Vector3.up, 3, Vector3.forward, out RaycastHit hit, 100f, 1 << 6))
        {
            StartThrow(true);
        }
        else
        {
            StartThrow(false);
        }
    }
    OffHandItemUI OffHandItem;


    public void FightUpdate()
    {
        OffHandItem?.Tick();
    }
    const float ThrowRate = 1.35f;
    public void StartThrow(bool val = true)
    {
        // if (HandItem == null)
        // {
        //     return;
        // }
        animationController.RightHandAttack(val);
        // Debug.Log("Hand speed " + HandItem.data.BaseSpeed);
        ItemData data;
        if (GetEquippedItem(WhereSlot.Hand))
        {
            data = (ItemData)GetEquippedItem(WhereSlot.Hand).data;
        }
        else
        {
            data = DefaultShuriken;
        }
        animationController.SetHandSpeed(data.BaseSpeed * ThrowRate + Stats.AttackSpeed.GetValue());
    }

    private void OnGameOver(object sender, EventArgs e)
    {
        // throw new NotImplementedException();
        ChangeState(PlayerState.Wait);
    }

    internal void DoneBoard()
    {
        throw new NotImplementedException();
    }

    internal void GoingToFight(bool v)
    {
        Movement.UseParentedMovement(v);
        if (v)
        {
            StartThrow(true);
            ChangeCamera(1);
        }
        else
        {
            StartThrow(false);
            ChangeCamera(0);
        }
    }

    internal void TakeCoin(Transform posTransform)
    {
        Coin coin = Instantiate(CoinPF, posTransform.position + Vector3.up, Quaternion.identity);
        coin.GotoPosAndAdd();
    }

    internal void AddToSkill(SkillSO skill)
    {
        if (HasSkill(skill) && !skill.CanEquipOverlap)
        {
            Debug.LogError("Skill already added: " + skill.name);
            return;
        }
        var InsObj = Instantiate(skill.Prefab, transform.position, Quaternion.identity, transform);
        InsObj.SetSO(skill);
        InsObj.OnEquipped();
        skills.Add(InsObj);
        // skill.Equip();
    }
    public int SkillCount(SkillSO skillSO)
    {
        return skills.Count(s => s.SO == skillSO);
    }
    public bool HasSkill(SkillSO skillSO)
    {
        return skills.Any(s => s.SO == skillSO);
    }

    internal void RemoveSkill(BaseSkill skill)
    {
        if (skills.Contains(skill))
        {
            skill.OnUnEquip();
            skills.Remove(skill);
            Destroy(skill.gameObject);
            // skill.UnEquip();
        }
    }

    public void UpgradeSkill(SkillSO current)
    {
        if (current.nextLevel == null)
        {
            Debug.LogWarning("No upgrade available for this skill.");
            return;
        }

        // Find existing skill
        var existing = skills.FirstOrDefault(s => s.SO == current);
        if (existing != null)
        {
            RemoveSkill(existing); // Remove old skill
        }

        AddToSkill(current.nextLevel);     // Add upgraded skill
    }

    // public Transform GetRightFoot()
    // {
    //     return rightFoot;
    // }

    // public Transform GetLeftFoot()
    // {
    //     return leftFoot;
    // }

    // public Transform GetHeadTransform()
    // {
    //     return head;
    // }

    // public Transform GetChest()
    // {
    //     return chest;
    // }

    public Transform GetNeededTransform(WhereSlot where)
    {
        switch (where)
        {
            case WhereSlot.Foot: return rightFoot;
            case WhereSlot.LeftFoot: return leftFoot;
            case WhereSlot.Chest: return chest;
            case WhereSlot.Head: return head;
            case WhereSlot.Hand: return hand;
            default: return transform;
        }
    }
    public bool HasMoney(int compareMoney)
    {
        return GameManager.Instance.Coin >= compareMoney;
    }

    internal void UseMoney(int price)
    {
        GameManager.Instance.Coin -= price;
    }

    internal void GiveMoney(int price)
    {
        GameManager.Instance.Coin += price;
    }
}

public enum PlayerState
{
    None, Wait, Obs, Fight,
    Collect
}
