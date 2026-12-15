using UnityEngine;

public class PlayerMediator : MonoBehaviour
{
    private RunProgressionManager progressionManager;
    private CameraController cameraController;
    private GameMenuUIController menuUIController;
    private DeathPanelUI deathPanel;
    private DifficultyStatsTracker statsTracker;
    private RunWallet runWallet;
    private PlayerDataManager playerData;

    private PlayerInputHandler inputHandler;
    private PlayerPhysics playerPhysics;
    private PlayerAnimator playerAnimator;

    private float currentSpeedMultiplier = 1f;
    private bool isDead;

    void Awake()
    {
        progressionManager = FindObjectOfType<RunProgressionManager>();
        cameraController = FindObjectOfType<CameraController>();
        menuUIController = FindObjectOfType<GameMenuUIController>();
        deathPanel = ResolveDeathPanel();
        statsTracker = FindObjectOfType<DifficultyStatsTracker>();
        runWallet = FindObjectOfType<RunWallet>();
        playerData = FindObjectOfType<PlayerDataManager>();

        inputHandler = GetComponent<PlayerInputHandler>();
        playerPhysics = GetComponent<PlayerPhysics>();
        playerAnimator = GetComponent<PlayerAnimator>();
    }

    DeathPanelUI ResolveDeathPanel()
    {
        // Панель смерти стартует выключенной, поэтому FindObjectOfType
        // её не находит — сначала ищем явно по объекту сцены.
        GameObject gameUI = GameObject.Find("GameUI");
        if (gameUI != null)
        {
            DeathPanelUI inUi = gameUI.GetComponentInChildren<DeathPanelUI>(true);
            if (inUi != null) return inUi;
        }

        DeathPanelUI[] all = Resources.FindObjectsOfTypeAll<DeathPanelUI>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null) continue;
            if (!all[i].gameObject.scene.IsValid()) continue;

            return all[i];
        }

        return null;
    }

    void Start()
    {
        playerAnimator.ResetAll();
        if (statsTracker != null) statsTracker.StartRun();

        if (deathPanel == null) deathPanel = ResolveDeathPanel();
        if (deathPanel != null) deathPanel.Register(this);
    }

    void OnEnable()
    {
        inputHandler.OnJumpRequested += HandleJump;
        inputHandler.OnSlideRequested += HandleSlide;
        inputHandler.OnRollRequested += HandleRoll;

        inputHandler.OnHoldUp += HandleHoldJump;
        inputHandler.OnHoldDown += HandleHoldSlide;
        inputHandler.OnHoldRight += HandleHoldRoll;

        playerPhysics.OnSlideEnded += HandleSlideEnd;
        playerPhysics.OnRollEnded += HandleRollEnd;
    }

    void OnDisable()
    {
        inputHandler.OnJumpRequested -= HandleJump;
        inputHandler.OnSlideRequested -= HandleSlide;
        inputHandler.OnRollRequested -= HandleRoll;

        inputHandler.OnHoldUp -= HandleHoldJump;
        inputHandler.OnHoldDown -= HandleHoldSlide;
        inputHandler.OnHoldRight -= HandleHoldRoll;

        playerPhysics.OnSlideEnded -= HandleSlideEnd;
        playerPhysics.OnRollEnded -= HandleRollEnd;
    }

    void Update()
    {
        CalculateSpeedMultiplier();

        if (isDead) return;

        if (PlayerPrefs.GetInt("isGameStarted") == 1 && !playerAnimator.IsVenting)
        {
            if (playerPhysics.IsGrounded && !playerPhysics.IsSliding && !playerPhysics.IsRolling && !playerPhysics.IsJumping)
            {
                playerAnimator.PlayRun();
            }
        }
    }

    void CalculateSpeedMultiplier()
    {
        if (progressionManager != null)
        {
            float speedFactor = 1f + (progressionManager.TotalSpeedIndex - 1f) / 2f;

            currentSpeedMultiplier = speedFactor * progressionManager.WorldSlowdown;
        }
        else
        {
            currentSpeedMultiplier = 1f;
        }
    }

    void HandleJump()
    {
        if (isDead) return;

        if (statsTracker != null) statsTracker.TrackAction();
        playerAnimator.PlayJump();
        playerPhysics.PerformJump(currentSpeedMultiplier);
    }

    void HandleSlide()
    {
        if (isDead) return;

        if (statsTracker != null) statsTracker.TrackAction();
        playerAnimator.StopRun();
        playerAnimator.PlaySlide(currentSpeedMultiplier);
        playerPhysics.PerformSlide(currentSpeedMultiplier);

        if (cameraController != null) cameraController.StartSlideFOV();
    }

    void HandleRoll()
    {
        if (isDead) return;

        if (statsTracker != null) statsTracker.TrackAction();
        playerAnimator.StopRun();
        playerAnimator.PlayRoll(currentSpeedMultiplier);
        playerPhysics.PerformRoll(currentSpeedMultiplier);

        if (cameraController != null) cameraController.StartRollFOV();
        if (progressionManager != null) progressionManager.DashForward(1.4f, playerPhysics.rollDuration / currentSpeedMultiplier);
    }

    void HandleHoldJump()
    {
        if (isDead) return;
        playerPhysics.ExtendCurrentJump();
    }

    void HandleHoldSlide()
    {
        if (isDead) return;

        playerAnimator.PlayLongSlide(currentSpeedMultiplier);
        playerPhysics.ExtendCurrentSlide();

        if (cameraController != null) cameraController.StartLongSlideFOV();
    }

    void HandleHoldRoll()
    {
        if (isDead) return;

        playerAnimator.PlayLongRoll(currentSpeedMultiplier);
        playerPhysics.ExtendCurrentRoll();

        if (cameraController != null) cameraController.StartLongRollFOV();

        if (progressionManager != null)
        {
            float longDuration = (playerPhysics.rollDuration * playerPhysics.longRollDurationMultiplier) / currentSpeedMultiplier;
            progressionManager.DashForward(1.4f, longDuration);
        }
    }

    void HandleSlideEnd()
    {
        playerAnimator.StopSlide();
        if (cameraController != null) cameraController.EndSlideFOV();
    }

    void HandleRollEnd()
    {
        playerAnimator.StopRoll();
        if (cameraController != null) cameraController.EndRollFOV();
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Platform"))
        {
            if (isDead) return;

            playerAnimator.PlayLand();
            if (PlayerPrefs.GetInt("isGameStarted") == 1)
            {
                playerAnimator.PlayRun();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.tag != "GroundObstacle") return;
        if (isDead) return;

        isDead = true;

        playerAnimator.PlayDeath();
        if (cameraController != null) cameraController.PlayShake(2f, 0.3f);
        if (progressionManager != null) progressionManager.StopRun();
        if (inputHandler != null) inputHandler.SetInputBlocked(true);
        if (statsTracker != null) statsTracker.EndRun();
        if (menuUIController != null) menuUIController.OnPlayerDeath();

        PlayerDeathExplosion explosion = GetComponent<PlayerDeathExplosion>();
        if (explosion != null) explosion.PlayExplosion();

        if (deathPanel == null) deathPanel = ResolveDeathPanel();
        if (deathPanel != null) deathPanel.Show();
    }

    public bool IsDead { get { return isDead; } }

    public void Revive()
    {
        if (!isDead) return;

        isDead = false;

        if (inputHandler != null) inputHandler.SetInputBlocked(false);

        playerPhysics.ResetPhysics();

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = true;

        playerAnimator.ResetToIdle();
        playerAnimator.PlayRun();

        if (progressionManager != null) progressionManager.ResumeRun();

        if (statsTracker != null) statsTracker.StartRun();
    }

    public void ReturnToMenu()
    {
        if (runWallet != null) runWallet.Commit();

        isDead = false;

        if (inputHandler != null) inputHandler.SetInputBlocked(false);

        playerPhysics.ResetPhysics();

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = true;

        playerAnimator.ResetToIdle();
        playerAnimator.StopRun();

        if (progressionManager != null) progressionManager.StopRun();

        if (menuUIController != null) menuUIController.OnPlayerDeath();
    }
}
