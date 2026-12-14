using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Stage select header button: opens the battle history popup (last
/// <see cref="BattleHistory.MaxRecords"/> battles, damage per character).
/// </summary>
[RequireComponent(typeof(Button))]
public class BattleHistoryButton : MonoBehaviour
{
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        button.onClick.AddListener(OpenHistory);
    }

    private void OnDisable()
    {
        button.onClick.RemoveListener(OpenHistory);
    }

    public void OpenHistory()
    {
        if (BattleHistoryUI.Open == null)
            BattleHistoryUI.Show(null);
    }
}
