using UnityEngine;

public class AxisMotionController : MonoBehaviour
{
    [System.Serializable]
    public class AxisMotion
    {
        [Header("Movimentação")]
        public Vector2 moveSpeedRange = new Vector2(-0.5f, 0.5f);
        public Vector2 moveChangeTimeRange = new Vector2(2f, 5f);
        public Vector2 moveReturnTimeRange = new Vector2(1f, 3f);
        public Vector2 moveDistanceLimit = new Vector2(-1f, 1f);

        [Header("Rotação")]
        public Vector2 rotateSpeedRange = new Vector2(-10f, 10f);
        public Vector2 rotateChangeTimeRange = new Vector2(2f, 5f);
        public Vector2 rotateReturnTimeRange = new Vector2(1f, 3f);
        public Vector2 rotateAngleLimit = new Vector2(-30f, 30f);

        [HideInInspector] public float currentMoveSpeed;
        [HideInInspector] public float targetMoveSpeed;
        [HideInInspector] public float moveChangeTimer;
        [HideInInspector] public float moveChangeDuration;
        [HideInInspector] public bool isReturningMove;
        [HideInInspector] public float moveReturnTimer;
        [HideInInspector] public float moveReturnDuration;

        [HideInInspector] public float currentRotateSpeed;
        [HideInInspector] public float targetRotateSpeed;
        [HideInInspector] public float rotateChangeTimer;
        [HideInInspector] public float rotateChangeDuration;
        [HideInInspector] public bool isReturningRotate;
        [HideInInspector] public float rotateReturnTimer;
        [HideInInspector] public float rotateReturnDuration;
    }

    [Header("Movimentação por Eixo")]
    public AxisMotion xAxis;
    public AxisMotion yAxis;
    public AxisMotion zAxis;

    private Vector3 currentMoveOffset;
    private Vector3 currentRotateOffset; // Em graus

    void Start()
    {
        currentMoveOffset = Vector3.zero;
        currentRotateOffset = Vector3.zero;

        InitializeAxis(xAxis);
        InitializeAxis(yAxis);
        InitializeAxis(zAxis);
    }

    void Update()
    {
        UpdateAxis(xAxis, 0);
        UpdateAxis(yAxis, 1);
        UpdateAxis(zAxis, 2);

        ApplyOffsets();
    }

    void InitializeAxis(AxisMotion axis)
    {
        axis.currentMoveSpeed = Random.Range(axis.moveSpeedRange.x, axis.moveSpeedRange.y);
        axis.targetMoveSpeed = axis.currentMoveSpeed;
        axis.moveChangeDuration = Random.Range(axis.moveChangeTimeRange.x, axis.moveChangeTimeRange.y);
        axis.moveChangeTimer = 0f;
        axis.isReturningMove = false;

        axis.currentRotateSpeed = Random.Range(axis.rotateSpeedRange.x, axis.rotateSpeedRange.y);
        axis.targetRotateSpeed = axis.currentRotateSpeed;
        axis.rotateChangeDuration = Random.Range(axis.rotateChangeTimeRange.x, axis.rotateChangeTimeRange.y);
        axis.rotateChangeTimer = 0f;
        axis.isReturningRotate = false;
    }

    void UpdateAxis(AxisMotion axis, int axisIndex)
    {
        // MOVIMENTO
        if (axis.isReturningMove)
        {
            axis.moveReturnTimer += Time.deltaTime;
            float t = Mathf.Clamp01(axis.moveReturnTimer / axis.moveReturnDuration);
            currentMoveOffset[axisIndex] = Mathf.Lerp(currentMoveOffset[axisIndex], 0f, t);

            if (axis.moveReturnTimer >= axis.moveReturnDuration)
            {
                axis.isReturningMove = false;
                axis.moveChangeTimer = 0f;
            }
        }
        else
        {
            axis.moveChangeTimer += Time.deltaTime;
            if (axis.moveChangeTimer >= axis.moveChangeDuration)
            {
                axis.isReturningMove = true;
                axis.moveReturnDuration = Random.Range(axis.moveReturnTimeRange.x, axis.moveReturnTimeRange.y);
                axis.moveReturnTimer = 0f;
                axis.targetMoveSpeed = Random.Range(axis.moveSpeedRange.x, axis.moveSpeedRange.y);
                axis.moveChangeDuration = Random.Range(axis.moveChangeTimeRange.x, axis.moveChangeTimeRange.y);
            }
            else
            {
                axis.currentMoveSpeed = Mathf.Lerp(axis.currentMoveSpeed, axis.targetMoveSpeed, Time.deltaTime / axis.moveChangeDuration);
                currentMoveOffset[axisIndex] += axis.currentMoveSpeed * Time.deltaTime;
                currentMoveOffset[axisIndex] = Mathf.Clamp(currentMoveOffset[axisIndex], axis.moveDistanceLimit.x, axis.moveDistanceLimit.y);
            }
        }

        // ROTAÇÃO
        if (axis.isReturningRotate)
        {
            axis.rotateReturnTimer += Time.deltaTime;
            float t = Mathf.Clamp01(axis.rotateReturnTimer / axis.rotateReturnDuration);
            currentRotateOffset[axisIndex] = Mathf.Lerp(currentRotateOffset[axisIndex], 0f, t);

            if (axis.rotateReturnTimer >= axis.rotateReturnDuration)
            {
                axis.isReturningRotate = false;
                axis.rotateChangeTimer = 0f;
            }
        }
        else
        {
            axis.rotateChangeTimer += Time.deltaTime;
            if (axis.rotateChangeTimer >= axis.rotateChangeDuration)
            {
                axis.isReturningRotate = true;
                axis.rotateReturnDuration = Random.Range(axis.rotateReturnTimeRange.x, axis.rotateReturnTimeRange.y);
                axis.rotateReturnTimer = 0f;
                axis.targetRotateSpeed = Random.Range(axis.rotateSpeedRange.x, axis.rotateSpeedRange.y);
                axis.rotateChangeDuration = Random.Range(axis.rotateChangeTimeRange.x, axis.rotateChangeTimeRange.y);
            }
            else
            {
                axis.currentRotateSpeed = Mathf.Lerp(axis.currentRotateSpeed, axis.targetRotateSpeed, Time.deltaTime / axis.rotateChangeDuration);
                currentRotateOffset[axisIndex] += axis.currentRotateSpeed * Time.deltaTime;
                currentRotateOffset[axisIndex] = Mathf.Clamp(currentRotateOffset[axisIndex], axis.rotateAngleLimit.x, axis.rotateAngleLimit.y);
            }
        }
    }

    void ApplyOffsets()
    {
        // Aqui, em vez de sobrescrever, aplicamos o OFFSET em cima da posição/rotação já existentes!
        transform.localPosition = currentMoveOffset;
        transform.localRotation = Quaternion.Euler(currentRotateOffset);
    }
}
