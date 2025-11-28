using UnityEngine;

public class CameraOrbitController : MonoBehaviour
{
    [Header("Alvo (normalmente a canoa)")]
    public Transform target;

    [Header("Parâmetros base da órbita")]
    public float minDistance = 4f;
    public float maxDistance = 7f;
    public float minHeight = 1f;
    public float maxHeight = 3f;
    public float minAngle = 90f;
    public float maxAngle = 180f;
    public float minDuration = 3f;
    public float maxDuration = 6f;

    [Header("Delay entre órbitas")]
    public float waitBetweenOrbits = 8f;

    [Header("Delay de seguimento")]
    public float followDelay = 1.2f;

    [Header("Curvas de transição")]
    public AnimationCurve orbitEase = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AnimationCurve returnEase = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Altura do foco (para look-at)")]
    public float lookAtHeight = 1.5f;

    private bool isOrbiting = false;
    private float orbitTimer = 0f;
    private float orbitProgress = 0f;

    private float currentDistance;
    private float currentHeight;
    private float currentAngle;
    private float currentDuration;
    private bool clockwise;

    private Vector3 defaultOffset;
    private Vector3 targetOffset;
    private Quaternion targetRotation;

    void Start()
    {
        if (target == null && transform.parent != null)
            target = transform.parent;

        ResetToDefaultPosition();
    }

    void Update()
    {
        orbitTimer += Time.deltaTime;

        if (!isOrbiting && orbitTimer >= waitBetweenOrbits)
        {
            StartNewOrbit();
        }

        if (isOrbiting)
        {
            orbitProgress += Time.deltaTime / currentDuration;
            float easedT = orbitEase.Evaluate(orbitProgress);

            float angle = easedT * currentAngle * (clockwise ? 1 : -1);
            Quaternion rot = Quaternion.Euler(0f, angle, 0f);

            Vector3 offset = rot * Vector3.back * currentDistance + Vector3.up * currentHeight;
            Vector3 desiredPosition = target.position + offset;
            Vector3 lookTarget = target.position + Vector3.up * lookAtHeight;

            transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime / followDelay);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookTarget - transform.position), Time.deltaTime / followDelay);

            if (orbitProgress >= 1f)
            {
                EndOrbit();
            }
        }
        else
        {
            Vector3 desiredPosition = target.position + defaultOffset;
            Vector3 lookTarget = target.position + Vector3.up * lookAtHeight;

            float t = returnEase.Evaluate(Time.deltaTime / followDelay);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookTarget - transform.position), t);
        }
    }

    void ResetToDefaultPosition()
    {
        currentDistance = (minDistance + maxDistance) / 2f;
        currentHeight = (minHeight + maxHeight) / 2f;
        defaultOffset = Quaternion.Euler(15f, 0f, 0f) * Vector3.back * currentDistance + Vector3.up * currentHeight;

        transform.position = target.position + defaultOffset;
        transform.rotation = Quaternion.LookRotation(target.position + Vector3.up * lookAtHeight - transform.position);
    }

    void StartNewOrbit()
    {
        currentDistance = Random.Range(minDistance, maxDistance);
        currentHeight = Random.Range(minHeight, maxHeight);
        currentAngle = Random.Range(minAngle, maxAngle);
        currentDuration = Random.Range(minDuration, maxDuration);
        clockwise = Random.value > 0.5f;

        orbitTimer = 0f;
        orbitProgress = 0f;
        isOrbiting = true;
    }

    void EndOrbit()
    {
        isOrbiting = false;
        orbitTimer = 0f;
        orbitProgress = 0f;
    }
}
