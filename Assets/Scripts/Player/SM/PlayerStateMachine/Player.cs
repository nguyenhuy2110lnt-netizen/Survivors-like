using UnityEngine;

public class Player : MonoBehaviour
{
    public static Player Instance { get; private set; }
    public PlayerStateMachine StateMachine { get; private set; }
    public PlayerIdleState IdleState { get; private set; }
    public PlayerMoveState MoveState { get; private set; }
    public PlayerHoeState HoeState { get; private set; }
    public PlayerAxeState AxeState { get; private set; }
    public PlayerWaterState WaterState { get; private set; }

    public Animator Anim { get; private set; }
    public PlayerInputHandler InputHandler { get; private set; }
    public HoeController HoeController { get; private set; }
    public PlayerHealth Health { get; private set; }
    public Rigidbody2D RB { get; private set; }
    public Vector2 CurrentVelocity { get; private set; }
    public PlayerData Data { get; private set; }

    public float MovementSpeed
    {
        get
        {
            if (Data == null)
                return 0f;

            PlayerUpgradeStats upgrades = GetComponent<PlayerUpgradeStats>();
            return Data.movementVelocity *
                (upgrades == null ? 1f : upgrades.MovementSpeedMultiplier * upgrades.TemporaryMovementSpeedMultiplier);
        }
    }

    [SerializeField] private PlayerData playerData;
    private FarmSkillProgress farmSkillProgress;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Reuse the scene's configured spawn transform when returning to Farm,
            // then remove its duplicate Player object.
            Instance.transform.SetPositionAndRotation(transform.position, transform.rotation);
            Destroy(gameObject);
            return;
        }

        Instance = this;
    
        Anim = GetComponent<Animator>();
        InputHandler = GetComponent<PlayerInputHandler>();
        HoeController = GetComponent<HoeController>();
        Health = GetComponent<PlayerHealth>();
        RB = GetComponent<Rigidbody2D>();
        Data = playerData;

        StateMachine = new PlayerStateMachine();
        IdleState = new PlayerIdleState(this, StateMachine, playerData);
        MoveState = new PlayerMoveState(this, StateMachine, playerData);
        HoeState = new PlayerHoeState(this, StateMachine, playerData);
        AxeState = new PlayerAxeState(this, StateMachine, playerData);
        WaterState = new PlayerWaterState(this, StateMachine, playerData);

        farmSkillProgress = GetComponent<FarmSkillProgress>();
        if (farmSkillProgress == null)
            farmSkillProgress = gameObject.AddComponent<FarmSkillProgress>();
        farmSkillProgress.Changed += RefreshGameplayWeaponAvailability;
        RefreshGameplayWeaponAvailability();
    }

    private void OnDestroy()
    {
        if (farmSkillProgress != null)
            farmSkillProgress.Changed -= RefreshGameplayWeaponAvailability;
    }

    private void RefreshGameplayWeaponAvailability()
    {
        SetGameplayWeaponEnabled<Weapon>(true);
        SetGameplayWeaponEnabled<BallWeapon>(true);
        SetGameplayWeaponEnabled<BloodWeapon>(true);
        SetGameplayWeaponEnabled<LightningWeapon>(IsGameplaySkillLearned(FarmSkillIds.GameplayLightning));
        SetGameplayWeaponEnabled<Lightning2Weapon>(IsGameplaySkillLearned(FarmSkillIds.GameplayLightning2));
        SetGameplayWeaponEnabled<SwordWeapon>(IsGameplaySkillLearned(FarmSkillIds.GameplaySword));
        SetGameplayWeaponEnabled<BloodAreaWeapon>(IsGameplaySkillLearned(FarmSkillIds.GameplayBloodArea));
        SetGameplayWeaponEnabled<ImplosionWeapon>(IsGameplaySkillLearned(FarmSkillIds.GameplayImplosion));
    }

    private bool IsGameplaySkillLearned(string skillId)
    {
        return farmSkillProgress != null && farmSkillProgress.IsLearned(skillId);
    }

    private void SetGameplayWeaponEnabled<T>(bool isEnabled) where T : Behaviour
    {
        T[] weapons = GetComponentsInChildren<T>(true);
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null)
                weapons[i].enabled = isEnabled;
        }
    }

    private void Start()
    {
        StateMachine.Initialize(IdleState);
    }

    private void Update()
    {
        if (Health != null && Health.IsDead)
        {
            SetVelocity(Vector2.zero);
            return;
        }

        CurrentVelocity = RB.linearVelocity; 
        StateMachine.CurrentState.LogicUpdate();
    }

    private void FixedUpdate()
    {
        if (Health != null && Health.IsDead)
        {
            SetVelocity(Vector2.zero);
            return;
        }

        StateMachine.CurrentState.PhysicsUpdate();
    }

    public void SetVelocity(Vector2 velocity)
    {
        RB.linearVelocity = velocity;
        CurrentVelocity = velocity;
    }

    public bool TryStartHoe(HoeDirection direction)
    {
        if (HoeState == null || StateMachine == null || StateMachine.CurrentState == null ||
            StateMachine.CurrentState == HoeState || StateMachine.CurrentState == AxeState ||
            StateMachine.CurrentState == WaterState || Anim == null)
            return false;
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Famer" &&
            !FarmSkillAccess.RequireLearned(FarmSkillIds.Hoe))
            return false;

        HoeState.SetDirection(direction);
        StateMachine.ChangeState(HoeState);
        return true;
    }

    public bool TryStartAxe(AxeDirection direction)
    {
        if (AxeState == null || StateMachine == null || StateMachine.CurrentState == null ||
            StateMachine.CurrentState == AxeState || StateMachine.CurrentState == HoeState ||
            StateMachine.CurrentState == WaterState ||
            Anim == null || (Health != null && Health.IsDead))
            return false;
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Famer" &&
            !FarmSkillAccess.RequireLearned(FarmSkillIds.Axe))
            return false;

        AxeState.SetDirection(direction);
        StateMachine.ChangeState(AxeState);
        return true;
    }

    public bool TryStartWater(
        CropInstance crop,
        ToolHotbarManager wateringHotbar,
        ToolData wateringCanTool)
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Famer" ||
            crop == null || !crop.NeedsWater || wateringHotbar == null ||
            wateringHotbar.Role != ToolHotbarManager.HotbarRole.Farm || wateringCanTool == null ||
            wateringHotbar.SelectedTool != wateringCanTool ||
            StateMachine == null || Anim == null || (Health != null && Health.IsDead) ||
            (StateMachine.CurrentState != IdleState && StateMachine.CurrentState != MoveState))
        {
            return false;
        }

        Vector2 facing = InputHandler != null ? InputHandler.FacingDirection : Vector2.down;
        if (facing.sqrMagnitude <= 0.001f)
            facing = Vector2.down;

        HoeDirection direction;
        if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
            direction = facing.x < 0f ? HoeDirection.Left : HoeDirection.Right;
        else
            direction = facing.y < 0f ? HoeDirection.Down : HoeDirection.Up;

        WaterState.Prepare(crop, wateringHotbar, direction);
        StateMachine.ChangeState(WaterState);
        return true;
    }
}
