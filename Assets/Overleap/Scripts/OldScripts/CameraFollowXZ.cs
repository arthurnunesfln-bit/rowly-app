using UnityEngine;

public class CameraFollowXZ : MonoBehaviour
{
    [Header("Alvo (geralmente a canoa)")]
    public Transform target;

    [Header("Delay de movimento")]
    [Tooltip("Tempo para suavizar o movimento da câmera")]
    public float followDelay = 0.3f;

    [Header("Offset da câmera em relação ao alvo")]
    public Vector3 offset = new Vector3(0, 5, -7);

    private Vector3 velocity = Vector3.zero;

    void LateUpdate()
    {
        if (target == null) return;

        // Define o destino com X e Z do alvo + offset
        Vector3 targetPosition = new Vector3(target.position.x, 0, target.position.z) + offset;

        // Mantém a altura atual da câmera (Y não muda)
        targetPosition.y = transform.position.y;

        // Move suavemente até o destino, com o delay configurado
        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref velocity, followDelay);
    }
}
