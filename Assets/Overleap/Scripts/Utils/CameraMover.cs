using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CameraMover : MonoBehaviour
{
    [System.Serializable]
    public class CameraPosition
    {
        public Transform targetTransform;
        public float duration = 5f;
    }

    [Header("Configurações")]
    public Transform cameraTransform; // A câmera principal
    public List<CameraPosition> positions = new ();
    public Transform resultPosition;

    [Header("Transição suave")]
    [SerializeField] private float smoothTime = 0.5f;

    private int currentIndex = 0;
    private float timer = 0f;
    private bool isPaused = false;

    private Vector3 velocity;
    private Coroutine transition;

    void Start()
    {
        MoveCameraToCurrent();
    }

    void Update()
    {
        if (isPaused || positions.Count <= 1) return;

        timer += Time.deltaTime;

        // Não inclui resultPosition no ciclo
        if (timer >= positions[currentIndex].duration)
        {
            timer = 0f;
            currentIndex = (currentIndex + 1) % positions.Count;
            MoveCameraToCurrent();
        }
    }

    // ===== Troca direta (sem suavidade) =====
    void MoveCameraToCurrent()
    {
        if (positions.Count == 0 || cameraTransform == null) return;

        if (transition != null)
            StopCoroutine(transition);

        var target = positions[currentIndex].targetTransform;
        cameraTransform.position = target.position;
        cameraTransform.rotation = target.rotation;
    }

    // ===== Transição suave (para resultado) =====
    public void SwitchToResultPosition()
    {
        if (resultPosition == null || cameraTransform == null) return;

        if (transition != null)
            StopCoroutine(transition);

        transition = StartCoroutine(SmoothTransitionTo(resultPosition));
    }

    IEnumerator SmoothTransitionTo(Transform target)
    {
        float t = 0f;
        Quaternion startRot = cameraTransform.rotation;
        Quaternion endRot = target.rotation;

        while (Vector3.Distance(cameraTransform.position, target.position) > 0.05f || Quaternion.Angle(cameraTransform.rotation, endRot) > 1f)
        {
            cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, target.position, ref velocity, smoothTime);
            cameraTransform.rotation = Quaternion.Slerp(startRot, endRot, t);
            t += Time.deltaTime / smoothTime;
            yield return null;
        }

        cameraTransform.position = target.position;
        cameraTransform.rotation = target.rotation;
    }

    // ===== Controles públicos =====
    public void PauseSwitching(bool pause = true)
    {
        isPaused = pause;
    }

    public void SwitchToIndex(int index, bool pauseAfter = true)
    {
        if (positions.Count == 0) return;
        currentIndex = Mathf.Clamp(index, 0, positions.Count - 1);
        timer = 0f;
        MoveCameraToCurrent();
        isPaused = pauseAfter;
    }

    public void SwitchToTarget(Transform target, bool pauseAfter = true)
    {
        if (target == null || positions.Count == 0) return;
        int idx = positions.FindIndex(p => p.targetTransform == target);
        if (idx >= 0) SwitchToIndex(idx, pauseAfter);
    }
}

