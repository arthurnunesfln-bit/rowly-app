using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Wrapper para o botão de check-in diário com estados de seleção e rótulos.
/// </summary>
public class DailyCheckInButton : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private CheckInBox checkInBox;
    
    private DailyCheckInModel currentModel;
    private Action<DailyCheckInModel> onClick;
    
    void Awake()
    {
        if (button == null)
            button = GetComponent<Button>();
        
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClick);
            button.onClick.AddListener(HandleClick);
        }
        else
        {
            Debug.LogError($"[DailyCheckInButton] Button não configurado em {gameObject.name}");
        }
    }
    
    void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(HandleClick);
    }
    
    public void Configure(DailyCheckInModel model, Action<DailyCheckInModel> onClickCallback)
    {
        currentModel = model;
        onClick = onClickCallback;
        
        ApplyState(model.HasWorkout, model.IsSelected);
        
        SetInteractable(model.IsInteractable);
    }
    
    public void SetSelected(bool selected)
    {
        currentModel.IsSelected = selected;
        ApplyState(currentModel.HasWorkout, selected);
    }
    
    public void SetHasWorkout(bool hasWorkout)
    {
        currentModel.HasWorkout = hasWorkout;
        ApplyState(hasWorkout, currentModel.IsSelected);
    }
    
    public void SetInteractable(bool interactable)
    {
        currentModel.IsInteractable = interactable;
        if (button != null)
            button.interactable = interactable;
        
        if (!interactable)
        {
            // modo semanal: manter visual ativo
            ApplyState(currentModel.HasWorkout, true);
        }
    }
    
    private void HandleClick()
    {
        onClick?.Invoke(currentModel);
    }
    
    [Serializable]
    public struct DailyCheckInModel
    {
        public int Index;
        public DateTime Date;
        public bool HasWorkout;
        public bool IsSelected;
        public bool IsInteractable;
    }
    
    private void ApplyState(bool hasWorkout, bool isSelected)
    {
        if (checkInBox != null)
            checkInBox.SetState(hasWorkout, isSelected);
    }
}


