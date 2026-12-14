
using UnityEngine;
using UnityEngine.Events;

public class GameOverTrigger : MonoBehaviour
{
    [Header("Character Life")]
    [SerializeField]
    private CharacterLifeController lifeController;

    [Header("Game Over UI")]
    [SerializeField]
    private GameObject gameOverPanel;

    [Header("Game Over Settings")]
    [SerializeField]
    private bool pauseGameOnGameOver = true;

    [SerializeField]
    private bool showPanelOnGameOver = true;

    [SerializeField, Tooltip("Show the damage-per-character summary over the Game Over panel.")]
    private bool showBattleSummary = true;

    [Header("Events")]
    [SerializeField]
    private UnityEvent onGameOver;

    public bool IsGameOver { get; private set; }

    private bool isSubscribed;

    private void Awake()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    private void Start()
    {
        if (lifeController == null)
        {
            lifeController =
                FindFirstObjectByType<CharacterLifeController>();
        }

        if (lifeController == null)
        {
            Debug.LogError(
                "[GameOverTrigger] CharacterLifeController was not found.",
                this);

            enabled = false;
            return;
        }

        if (lifeController.IsInitialized)
            SubscribeToCharacterLife();
    }

    private void Update()
    {
        if (IsGameOver || lifeController == null)
            return;

        if (!lifeController.IsInitialized)
            return;

        if (!isSubscribed)
            SubscribeToCharacterLife();

        CheckGameOver();
    }

    private void SubscribeToCharacterLife()
    {
        if (isSubscribed || lifeController == null)
            return;

        lifeController.CharacterDefeated +=
            HandleCharacterDefeated;

        isSubscribed = true;

        CheckGameOver();
    }

    private void HandleCharacterDefeated(int characterIndex)
    {
        if (IsGameOver)
            return;

        CheckGameOver();
    }

    private void CheckGameOver()
    {
        if (IsGameOver ||
            lifeController == null ||
            !lifeController.IsInitialized)
        {
            return;
        }

        if (lifeController.AllCharactersDefeated)
            TriggerGameOver();
    }

    public void TriggerGameOver()
    {
        if (IsGameOver)
            return;

        IsGameOver = true;

        // Saved to the battle history (scripted story losses included).
        BattleRecord battleRecord = BattleStatsTracker.Current != null
            ? BattleStatsTracker.Current.Finish(false)
            : null;

        // Scripted story losses continue the story instead of showing Game Over.
        if (StoryBattleController.Active != null &&
            StoryBattleController.Active.HandleDefeat())
        {
            return;
        }

        Debug.Log(
            "[GameOverTrigger] Game Over.",
            this);

        if (showPanelOnGameOver && gameOverPanel != null)
            gameOverPanel.SetActive(true);

        onGameOver?.Invoke();

        if (pauseGameOnGameOver)
            Time.timeScale = 0f;

        // Damage per character on top of the Game Over panel; closing it reveals the panel.
        if (showBattleSummary && battleRecord != null)
            BattleHistoryUI.Show(battleRecord, "CLOSE");
    }

    private void OnDestroy()
    {
        if (isSubscribed && lifeController != null)
        {
            lifeController.CharacterDefeated -=
                HandleCharacterDefeated;
        }
    }
}
