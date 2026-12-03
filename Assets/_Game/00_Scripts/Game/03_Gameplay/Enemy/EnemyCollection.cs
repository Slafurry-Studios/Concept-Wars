
using UnityEngine;

public class EnemyCollection : MonoBehaviour
{
    private Health[] enemyHealths;

    public bool IsCleared { get; private set; }

    private void Awake()
    {
        enemyHealths = GetComponentsInChildren<Health>(true);

        if (enemyHealths.Length == 0)
        {
            Debug.LogError(
                "[EnemyCollection] No enemy Health components found.",
                this);
        }
    }

    /// <summary>Counts an enemy spawned into this wave after it started (story respawns).</summary>
    public void Add(Health health)
    {
        if (health == null || enemyHealths == null || System.Array.IndexOf(enemyHealths, health) >= 0)
            return;

        System.Array.Resize(ref enemyHealths, enemyHealths.Length + 1);
        enemyHealths[enemyHealths.Length - 1] = health;
    }

    private void Update()
    {
        if (IsCleared || enemyHealths == null ||
            enemyHealths.Length == 0)
        {
            return;
        }

        foreach (Health enemyHealth in enemyHealths)
        {
            // Destroyed enemies no longer block wave completion.
            if (enemyHealth == null)
                continue;

            if (!enemyHealth.IsDead)
                return;
        }

        IsCleared = true;

        Debug.Log(
            $"[EnemyCollection] Collection '{name}' cleared.",
            this);
    }
}
