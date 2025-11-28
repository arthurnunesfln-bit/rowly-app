using UnityEngine;

public class CameraFollowWithDelay : MonoBehaviour
{
    [Header("Alvo (geralmente o barco)")]
    public Transform target;

    [Header("GameObject de Referência")]
    public Transform referenceObject;

    [Header("Delay de movimento (X e Z)")]
    [Tooltip("Tempo para suavizar o movimento da câmera nos eixos X e Z")]
    public float followDelay = 0.3f;

    [Header("Offset da câmera em relação ao alvo")]
    public Vector3 offset = new Vector3(0, 5, -7);

    private Vector3 velocity = Vector3.zero;

    void Start()
    {
        if (referenceObject != null)
        {
            // Inicializa a posição da câmera a partir do GameObject de referência
            transform.position = referenceObject.position;
        }
    }

    void LateUpdate()
    {
        if (target == null || referenceObject == null) return;

        // Calcula a posição da câmera apenas nos eixos X e Z com offset
        Vector3 targetPosition = new Vector3(target.position.x, 0, target.position.z) + offset;

        // Suaviza o movimento da câmera no eixo X e Z com base no delay
        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref velocity, followDelay);

        // Mantém a câmera apontada para o barco, mas apenas rotacionando no eixo Y global
        Vector3 directionToTarget = target.position - transform.position;
        directionToTarget.y = 0;  // Para não rotacionar no eixo Y local
        Quaternion rotation = Quaternion.LookRotation(directionToTarget);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotation, Time.deltaTime * 5);
    }
}
