using UnityEngine;

public class ChallengeSelectionManager : SelectionManager<ChallengeId>
{
    protected override void Start()
    {
        foreach (var slot in slots)
            slot.Init(this);

        // Define o ID que você quer começar selecionado
        var defaultId = ChallengeId.Easy;

        foreach (var slot in slots)
        {
            if (slot.slotId.Equals(defaultId))
            {
                SelectSlot(slot);
                break;
            }
        }
    }

    protected override void OnSlotSelected(ChallengeId id)
    {
        GameManager.Instance.SetChallenge(id);
    }
}
