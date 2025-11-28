using System.Collections;
using UnityEngine;

public class CameraBoostEffect : MonoBehaviour
{
    [SerializeField] private Camera cam;
    [SerializeField] private float zoomInDelta = -10f;      // quanto reduzir o FOV no pico (negativo)
    [SerializeField] private float zoomInTime = 0.1f;        // tempo pra chegar no FOV mais estreito
    [SerializeField] private float zoomOutTime = 0.5f;       // tempo pra voltar pro FOV original
    [SerializeField] private AnimationCurve easing = null;   // curva suave opcional

    private Coroutine routine;
    private float originalFov;

    public void PlayBoostEffect()
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(BoostFovRoutine());
    }

    private IEnumerator BoostFovRoutine()
    {
        if (cam == null) yield break;

        originalFov = cam.fieldOfView;
        float targetFov = originalFov + zoomInDelta;

        // Zoom-in rápido
        float t = 0f;
        while (t < zoomInTime)
        {
            t += Time.deltaTime;
            float k = t / zoomInTime;
            float eased = easing != null ? easing.Evaluate(k) : k;
            cam.fieldOfView = Mathf.Lerp(originalFov, targetFov, eased);
            yield return null;
        }

        cam.fieldOfView = targetFov;

        // Zoom-out suave
        t = 0f;
        while (t < zoomOutTime)
        {
            t += Time.deltaTime;
            float k = t / zoomOutTime;
            float eased = easing != null ? easing.Evaluate(k) : k;
            cam.fieldOfView = Mathf.Lerp(targetFov, originalFov, eased);
            yield return null;
        }

        cam.fieldOfView = originalFov;
        routine = null;
    }
}
