using UnityEngine;

public class CanoeRock : MonoBehaviour
{
    [Header("Amplitude do Balanço (em graus)")]
    public float amplitudeX = 2f;
    public float amplitudeY = 1f;
    public float amplitudeZ = 3f;

    [Header("Frequência do Balanço (ciclos por segundo)")]
    public float frequencyX = 0.5f;
    public float frequencyY = 0.3f;
    public float frequencyZ = 0.7f;

    private Vector3 initialRotation;
    private float timeOffsetX;
    private float timeOffsetY;
    private float timeOffsetZ;

    void Start()
    {
        // Guarda a rotação inicial para usar como base
        initialRotation = transform.localEulerAngles;

        // Aplica offsets aleatórios para deixar o movimento mais natural
        timeOffsetX = Random.Range(0f, 100f);
        timeOffsetY = Random.Range(0f, 100f);
        timeOffsetZ = Random.Range(0f, 100f);
    }

    void Update()
    {
        float angleX = Mathf.Sin((Time.time + timeOffsetX) * frequencyX * Mathf.PI * 2f) * amplitudeX;
        float angleY = Mathf.Sin((Time.time + timeOffsetY) * frequencyY * Mathf.PI * 2f) * amplitudeY;
        float angleZ = Mathf.Sin((Time.time + timeOffsetZ) * frequencyZ * Mathf.PI * 2f) * amplitudeZ;

        // Aplica a rotação resultante combinada
        transform.localEulerAngles = initialRotation + new Vector3(angleX, angleY, angleZ);
    }
}
