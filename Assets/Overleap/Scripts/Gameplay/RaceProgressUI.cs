using UnityEngine;
using UnityEngine.UI;

public class RaceProgressUI : MonoBehaviour
{
    [Header("Refs (UI)")]
    [SerializeField] private Image progressFill;
    [SerializeField] private RectTransform trackArea;
    [SerializeField] private RectTransform playerPin;
    [SerializeField] private RectTransform ghostPin;

    [Header("Ghost (opcional)")]
    [SerializeField] private GhostController ghost;

    [Header("Layout")]
    [SerializeField] private float verticalPadding = 6f;

    [Header("Smoothing")]
    [SerializeField] private float smoothSpeed = 10f; // maior = mais r�pido

    private RaceDataHub hub;
    private float currentPlayerProgress;
    private float currentGhostProgress;
    private bool lastGhostActiveState;

    private void Awake()
    {
        hub = RaceDataHub.Instance;
        // Estado inicial do ghost
        lastGhostActiveState = IsGhostActive();
        if (ghostPin != null) ghostPin.gameObject.SetActive(lastGhostActiveState);
    }

    private void Update()
    {
        if (hub == null) return;

        // PLAYER
        float targetPlayer = CalcProgress01(hub.DistanceMeters, hub.RaceDistance);
        currentPlayerProgress = Mathf.Lerp(currentPlayerProgress, targetPlayer, Time.deltaTime * smoothSpeed);

        if (progressFill) progressFill.fillAmount = currentPlayerProgress;
        if (playerPin) SetPinPosition(playerPin, currentPlayerProgress);

        // GHOST (s� se ativo/dispon�vel)
        bool isGhostActive = IsGhostActive();
        if (ghostPin && isGhostActive != lastGhostActiveState)
        {
            ghostPin.gameObject.SetActive(isGhostActive);
            lastGhostActiveState = isGhostActive;
        }

        if (isGhostActive && ghostPin)
        {
            // Free Run: usar distância atual do jogador como referência
            float referenceDistance = GameManager.Instance.IsFreeRun 
                ? hub.DistanceMeters  // Free Run: usar distância atual do jogador
                : hub.RaceDistance;   // Desafios fixos: usar distância fixa
            
            float targetGhost = CalcProgress01(ghost.GhostDistanceMeters, referenceDistance);
            currentGhostProgress = Mathf.Lerp(currentGhostProgress, targetGhost, Time.deltaTime * smoothSpeed);
            SetPinPosition(ghostPin, currentGhostProgress);
        }
    }

    private bool IsGhostActive()
    {
        // ativo no componente, ativo no GameObject, e tem replay v�lido
        return ghost != null
            && ghost.isActiveAndEnabled
            && ghost.gameObject.activeInHierarchy
            && ghost.IsGhostAvailable;
    }

    private float CalcProgress01(float distanceMeters, float totalMeters)
    {
        float denom = Mathf.Max(1f, totalMeters);
        return Mathf.Clamp01(distanceMeters / denom);
    }

    private void SetPinPosition(RectTransform pin, float progress01)
    {
        if (trackArea == null) return;

        var rect = trackArea.rect;
        float usableH = rect.height - 2f * verticalPadding;
        float yLocal = -rect.height * 0.5f + verticalPadding + usableH * progress01;

        var lp = pin.localPosition;
        lp.y = yLocal;
        pin.localPosition = lp;
    }
}
