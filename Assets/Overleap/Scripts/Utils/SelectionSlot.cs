using UnityEngine;
using UnityEngine.UI;

public abstract class SelectionSlot<T> : MonoBehaviour
{
    public T slotId;
    public GameObject highlightGraphic;

    protected Button button;
    protected SelectionManager<T> manager;

    public virtual void Init(SelectionManager<T> selectionManager)
    {
        manager = selectionManager;
        button = GetComponent<Button>();
        button.onClick.AddListener(OnClick);
    }

    protected virtual void OnClick()
    {
        manager.SelectSlot(this);
    }

    public virtual void SetSelected(bool selected)
    {
        if (highlightGraphic != null)
            highlightGraphic.SetActive(selected);
    }
}
