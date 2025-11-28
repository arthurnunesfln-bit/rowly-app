using UnityEngine;

[RequireComponent(typeof(GhostController))]
public class GhostAnimator : MonoBehaviour
{
    [Tooltip("A velocidade máxima esperada para normalizar a animação. Use o mesmo valor do CanoeAnimator do jogador.")]
    public float maxExpectedSpeed = 5.0f;

    private GhostController _ghostController;
    private Animator _animator;

    private void Awake()
    {
        _ghostController = GetComponent<GhostController>();
    }

    private void Update()
    {
        if (_animator == null || _ghostController == null) return;
        float ghostSpeed = _ghostController.CurrentSpeedMs;
        float normalizedSpeed = Mathf.Clamp01(ghostSpeed / maxExpectedSpeed);
        //Debug.Log(ghostSpeed);
        //Debug.Log(normalizedSpeed);
        _animator.SetFloat("rowingSpeed", normalizedSpeed);
    }

    public void SetAnimator(Animator animator)
    {
        _animator = animator;
    }
}