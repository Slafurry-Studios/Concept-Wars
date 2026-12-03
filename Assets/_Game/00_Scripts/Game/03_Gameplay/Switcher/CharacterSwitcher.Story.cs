using UnityEngine;

// Story battles: party changes in the middle of a fight (a teammate arriving
// late, one replacing another) and HP rules the battle script sets.
public partial class CharacterSwitcher
{
    public bool IsReady => isInitialized;

    public int SlotOf(CharacterData data)
    {
        if (!isInitialized || data == null)
            return -1;

        for (int i = 0; i < characters.Length; i++)
        {
            Character c = characters[i] != null ? characters[i].GetComponent<Character>() : null;
            if (c != null && c.Data == data)
                return i;
        }

        return -1;
    }

    public Health HealthAt(int index) =>
        isInitialized && index >= 0 && index < characterHealths.Length ? characterHealths[index] : null;

    public bool IsBenched(int index) =>
        isInitialized && index >= 0 && index < defeatedCharacters.Length &&
        defeatedCharacters[index] && characterHealths[index] != null && !characterHealths[index].IsDead;

    public RectTransform SwitchButtonRect(int index) =>
        index >= 0 && index < switchButtons.Length && switchButtons[index] != null
            ? (RectTransform)switchButtons[index].transform
            : null;

    /// <summary>
    /// Keeps a teammate off the field until <see cref="Join"/>: hidden from the
    /// HUD and not selectable. Never the character on the field.
    /// </summary>
    public void Bench(int index)
    {
        if (!isInitialized || index < 0 || index >= characters.Length || index == activeCharacterIndex)
            return;

        defeatedCharacters[index] = true;
        characters[index].SetActive(false);
        StatUI()?.SetPanelVisible(index, false);
        RefreshButtons();
    }

    /// <summary>A benched teammate arrives: full HP, shown in the HUD, ready to be switched in.</summary>
    public void Join(int index)
    {
        if (!isInitialized || index < 0 || index >= characters.Length)
            return;

        Health health = characterHealths[index];

        if (health != null)
        {
            if (health.IsDead)
                health.Revive(1f);
            else
                health.RestoreFullHealth();
        }

        defeatedCharacters[index] = false;
        StatUI()?.SetPanelVisible(index, true);
        StatUI()?.RefreshPanel(index);
        HandleCharacterRevived(index);
    }

    /// <summary>
    /// Another character takes over a team slot mid-battle. If the slot was on
    /// the field, the newcomer appears in its place and keeps fighting.
    /// </summary>
    public bool Replace(int index, CharacterData data)
    {
        if (!isInitialized || index < 0 || index >= characters.Length ||
            data == null || data.CharacterPrefab == null || isSwitching)
        {
            return false;
        }

        GameObject old = characters[index];
        Health oldHealth = characterHealths[index];
        bool wasActive = index == activeCharacterIndex;
        Vector3 position = old != null ? old.transform.localPosition : frontPosition.localPosition;

        GameObject instance = Instantiate(data.CharacterPrefab, characterParent);
        instance.transform.localPosition = position;
        instance.transform.localRotation = Quaternion.identity;

        Character character = instance.GetComponent<Character>();
        BoxCollider2D collider = instance.GetComponent<BoxCollider2D>();

        if (character == null || collider == null)
        {
            Debug.LogError($"[CharacterSwitcher] '{data.name}' can't join: its prefab needs Character and BoxCollider2D on the root.", instance);
            Destroy(instance);
            return false;
        }

        character.Initialize(data);

        Rigidbody2D body = instance.GetComponent<Rigidbody2D>();
        if (body != null)
            Destroy(body);

        // The arrays are shared with the life and combat controllers.
        characters[index] = instance;
        childColliders[index] = collider;
        characterHealths[index] = instance.GetComponent<Health>();
        defeatedCharacters[index] = false;
        ApplyPartyFloor(characterHealths[index]);

        lifeController.Rebind(index, oldHealth);
        gameplayInitializer.ReplaceCharacter(index, instance, character);
        FindFirstObjectByType<ExSkillController>()?.EnsureCharacter(character);
        StatUI()?.SetPanelVisible(index, true);
        StatUI()?.RefreshPanel(index);

        instance.SetActive(wasActive);

        if (old != null)
            Destroy(old);

        if (wasActive)
        {
            instance.transform.localPosition = ClampChildLocalPosition(index, frontPosition.localPosition);
            FitColliderToActiveCharacter();
            PlaySwitchInFeel(index, switchInInvulnerability, forced: true);
        }

        RefreshAutoShoot();
        RefreshButtons();
        NotifyActiveCharacterChanged();
        return true;
    }

    /// <summary>The party can't drop below this share of max HP (0 = off). Benched slots included.</summary>
    public void SetPartyFloor(float fraction)
    {
        if (!isInitialized)
            return;

        partyFloor = Mathf.Max(0f, fraction);

        foreach (Health health in characterHealths)
            ApplyPartyFloor(health);
    }

    private float partyFloor;

    private void ApplyPartyFloor(Health health)
    {
        if (health != null)
            health.MinHealth = partyFloor > 0f ? Mathf.Max(1f, health.MaxHealth * partyFloor) : 0f;
    }

    /// <summary>Sets every fielded teammate's HP to a share of max; fallen ones get up again.</summary>
    public void SetPartyHealth(float fraction)
    {
        if (!isInitialized)
            return;

        for (int i = 0; i < characters.Length; i++)
        {
            Health health = characterHealths[i];

            if (health == null || IsBenched(i))
                continue;

            if (health.IsDead)
            {
                lifeController.Revive(i);
                health.SetHealthFraction(fraction);
            }
            else
            {
                health.SetHealthFraction(fraction);
            }
        }
    }

    private CharacterStatUI statUI;

    private CharacterStatUI StatUI()
    {
        if (statUI == null)
            statUI = FindFirstObjectByType<CharacterStatUI>();

        return statUI;
    }
}
