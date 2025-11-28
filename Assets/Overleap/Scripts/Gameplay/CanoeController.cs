using UnityEngine;

public class CanoeController : MonoBehaviour
{
    [Tooltip("A velocidade de interpolação (Lerp) para suavizar o movimento da canoa.")]
    [SerializeField] private float lerpSpeed = 2.0f;

    [Tooltip("Fator de escala para converter metros do PM5 para unidades do Unity. Se 1 metro do PM5 = 1 unidade do Unity, use 1.")]
    [SerializeField] private float distanceScaleFactor = 1.0f;

    private RaceDataHub _raceDataHub;

    private Vector3 _startWorldPosition;
    private Vector3 _targetWorldPosition;

    private bool _frozen = false;
    private Vector3 _frozenPosition;


    void Start()
    {
        _raceDataHub = RaceDataHub.Instance;

        _startWorldPosition = transform.position;
        _targetWorldPosition = _startWorldPosition;
    }

    void Update()
    {
        if (_frozen)
        {
            transform.position = _frozenPosition;
            return;
        }

        _targetWorldPosition = GetTargetDistance();
        transform.position = Vector3.Lerp(transform.position, _targetWorldPosition, Time.deltaTime * lerpSpeed);
    }

    private Vector3 GetTargetDistance()
    {
        float displacementAmount = _raceDataHub.DistanceMeters * distanceScaleFactor;
        return _startWorldPosition + transform.forward * displacementAmount;
    }

    public void ResetCanoePosition()
    {
        _startWorldPosition = transform.position;
        _targetWorldPosition = _startWorldPosition;
    }

    public void FreezeAtCurrentPosition(bool on)
    {
        _frozen = on;
        if (on) _frozenPosition = transform.position;
    }

}
