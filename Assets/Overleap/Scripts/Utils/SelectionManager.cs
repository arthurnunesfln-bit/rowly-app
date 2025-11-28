using UnityEngine;
using System.Collections.Generic;

public abstract class SelectionManager<T> : MonoBehaviour
{
    public List<SelectionSlot<T>> slots;
    protected SelectionSlot<T> selectedSlot;

    protected virtual void Start()
    {
        foreach (var slot in slots)
            slot.Init(this);

        var gm = GameManager.Instance;
        var currentId = gm ? gm.CurrentCharacterId : CharacterId.Male; // fallback seguro

        if(currentId == CharacterId.Male)
            SelectSlot(slots[0]);
        else
            SelectSlot(slots[1]);
    }

    public virtual void SelectSlot(SelectionSlot<T> slot)
    {
        if (selectedSlot == slot)
            return;

        foreach (var s in slots)
            s.SetSelected(false);

        slot.SetSelected(true);
        selectedSlot = slot;

        OnSlotSelected(slot.slotId);
    }

    protected abstract void OnSlotSelected(T id);
}
