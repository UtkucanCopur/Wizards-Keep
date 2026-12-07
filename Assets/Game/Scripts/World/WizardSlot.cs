using UnityEngine;

public sealed class WizardSlot : MonoBehaviour
{
    [SerializeField] private int index;
    [SerializeField] private WizardTower occupant;
    [SerializeField] private SpriteRenderer rune;

    public int Index => index;
    public WizardTower Occupant => occupant;
    public bool IsEmpty => occupant == null;

    public void Configure(int slotIndex, SpriteRenderer marker)
    {
        index = slotIndex;
        rune = marker;
    }

    public void Place(WizardTower tower)
    {
        occupant = tower;
        if (rune != null) rune.color = new Color(.42f, .73f, .54f, 1f);
    }

    public WizardTower Clear()
    {
        WizardTower previous = occupant;
        occupant = null;
        if (rune != null) rune.color = Color.white;
        return previous;
    }
}
