using UnityEngine;

public class CanoeRockRandom : MonoBehaviour
{
    [Header("Limites de rotação (graus)")]
    public Vector2 xRotationRange = new Vector2(-2f, 2f);
    public Vector2 yRotationRange = new Vector2(-1f, 1f);
    public Vector2 zRotationRange = new Vector2(-3f, 3f);

    [Header("Probabilidade de ativação da rotação por eixo (0 = nunca, 1 = sempre)")]
    [Range(0f, 1f)] public float xAxisChanceRot = 1f;
    [Range(0f, 1f)] public float yAxisChanceRot = 1f;
    [Range(0f, 1f)] public float zAxisChanceRot = 1f;

    [Header("Limites de movimentação (posição local em metros)")]
    public Vector2 xPositionRange = new Vector2(-0.05f, 0.05f);
    public Vector2 yPositionRange = new Vector2(-0.02f, 0.02f);
    public Vector2 zPositionRange = new Vector2(-0.1f, 0.1f);

    [Header("Probabilidade de ativação da posição por eixo (0 = nunca, 1 = sempre)")]
    [Range(0f, 1f)] public float xAxisChancePos = 1f;
    [Range(0f, 1f)] public float yAxisChancePos = 1f;
    [Range(0f, 1f)] public float zAxisChancePos = 1f;

    [Header("Tempo de transição (segundos)")]
    public float minTransitionTime = 1.5f;
    public float maxTransitionTime = 3f;

    [Header("Velocidade de transição (multiplicador)")]
    public float minSpeedMultiplier = 0.8f;
    public float maxSpeedMultiplier = 1.2f;

    private Quaternion initialRotation;
    private Quaternion startRotation;
    private Quaternion targetRotation;

    private Vector3 initialPosition;
    private Vector3 startPosition;
    private Vector3 targetPosition;

    private float transitionTimer;
    private float transitionDuration;
    private float speedMultiplier;

    void Start()
    {
        initialRotation = transform.localRotation;
        initialPosition = transform.localPosition;
        SetNewTargetTransform();
    }

    void Update()
    {
        transitionTimer += Time.deltaTime * speedMultiplier;
        float t = Mathf.SmoothStep(0f, 1f, transitionTimer / transitionDuration);

        transform.localRotation = Quaternion.Lerp(startRotation, targetRotation, t);
        transform.localPosition = Vector3.Lerp(startPosition, targetPosition, t);

        if (transitionTimer >= transitionDuration)
        {
            SetNewTargetTransform();
        }
    }

    void SetNewTargetTransform()
    {
        // ROTATION
        startRotation = transform.localRotation;

        float xRot = Random.value <= xAxisChanceRot ? Random.Range(xRotationRange.x, xRotationRange.y) : 0f;
        float yRot = Random.value <= yAxisChanceRot ? Random.Range(yRotationRange.x, yRotationRange.y) : 0f;
        float zRot = Random.value <= zAxisChanceRot ? Random.Range(zRotationRange.x, zRotationRange.y) : 0f;

        targetRotation = initialRotation * Quaternion.Euler(xRot, yRot, zRot);

        // POSITION
        startPosition = transform.localPosition;

        float xPos = Random.value <= xAxisChancePos ? Random.Range(xPositionRange.x, xPositionRange.y) : 0f;
        float yPos = Random.value <= yAxisChancePos ? Random.Range(yPositionRange.x, yPositionRange.y) : 0f;
        float zPos = Random.value <= zAxisChancePos ? Random.Range(zPositionRange.x, zPositionRange.y) : 0f;

        targetPosition = initialPosition + new Vector3(xPos, yPos, zPos);

        // TIMING
        transitionDuration = Random.Range(minTransitionTime, maxTransitionTime);
        speedMultiplier = Random.Range(minSpeedMultiplier, maxSpeedMultiplier);
        transitionTimer = 0f;
    }
}
