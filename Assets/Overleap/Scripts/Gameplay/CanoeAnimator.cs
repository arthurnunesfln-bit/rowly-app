using UnityEngine;

public class CanoeAnimator : MonoBehaviour
{
    public float maxExpectedSpeed = 5.0f;

    private RaceDataHub _raceDataHub;
    private Animator _animator;

    private bool _forceIdle = false;

    private void Awake()
    {
        _raceDataHub = RaceDataHub.Instance;
    }

    public void SetAnimator(Animator animator)
    {
        _animator = animator;
    }

    private void Update()
    {
        if (_animator == null) return;

        if (_forceIdle || !_raceDataHub.RaceStarted)
        {
            _animator.SetFloat("rowingSpeed", 0f);
            return;
        }

        float normalizedSpeed = Mathf.Clamp01(_raceDataHub.CalculatedSpeedMs / maxExpectedSpeed);
        _animator.SetFloat("rowingSpeed", normalizedSpeed);
    }

    public void ForceIdle(bool on = true)
    {
        _forceIdle = on;
        if (on && _animator) _animator.SetFloat("rowingSpeed", 0f);
    }
}
