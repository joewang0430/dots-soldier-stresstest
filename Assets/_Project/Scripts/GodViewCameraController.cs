using UnityEngine;


/// <summary>
/// 上帝视角相机控制：
/// - WASD：水平面移动（相机朝向决定前进方向，但锁定在 XZ 平面）
/// - Shift：加速
/// - Q/E：升降
/// - 滚轮：沿相机前方缩放（推近/拉远）
/// - 鼠标移动：旋转视角（Yaw/Pitch）
/// </summary>

[DisallowMultipleComponent]
public sealed class GodViewCameraController : MonoBehaviour
{
    [Header("移动")]
    [SerializeField] private float moveSpeed = 20f;          // 普通移动速度
    [SerializeField] private float shiftMultiplier = 2.5f;   // Shift 加速倍率
    [SerializeField] private float verticalSpeed = 12f;      // Q/E 升降速度

    [Header("缩放")]
    [SerializeField] private float zoomSpeed = 60f;          // 滚轮缩放速度（沿相机 forward）
    [SerializeField] private float minZoomDistance = 5f;     // 与“目标点”的最小距离（防止穿模/太近）
    [SerializeField] private float maxZoomDistance = 200f;   // 最大距离

    [Header("旋转")]
    [SerializeField] private float mouseSensitivity = 2.5f;  // 鼠标灵敏度
    [SerializeField] private float minPitch = 10f;           // 俯仰角下限（防止看向地平线以下）
    [SerializeField] private float maxPitch = 85f;           // 俯仰角上限（防止翻转）
    [SerializeField] private bool lockCursorOnPlay = true;   // Play 后锁定鼠标到窗口中心
    [SerializeField] private bool requireRightMouseToLook = false; // 是否需要按住鼠标右键才旋转（不需要就设 false）

    // 用一个“观察点”(pivot) 来更稳定地做缩放：相机围绕 pivot 前后移动
    private Vector3 pivot;  // 支点/焦点（世界坐标）
    private float yaw;      // 水平旋转角（绕世界的 Y 轴转，左右转）（Unity 的 transform.eulerAngles / Quaternion.Euler 用度）
    private float pitch;    // 垂直旋转角（抬头/低头）
    private float distance; // 相机到 pivot 的距离（缩放/滚轮控制）

    private void Awake()
    {
        // 初始化角度为当前 Transform 的角度
        var euler = transform.rotation.eulerAngles;
        yaw = euler.y;
        pitch = NormalizePitch(euler.x);

        // pivot 默认设为相机正下方的地面投影点（你也可以改成某个跟随目标）
        pivot = new Vector3(transform.position.x, 0f, transform.position.z);

        // distance 初始化为相机到 pivot 的距离
        distance = Vector3.Distance(transform.position, pivot);
        distance = Mathf.Clamp(distance, minZoomDistance, maxZoomDistance);

        ApplyTransform();
    }

    private void OnEnable()
    {
        if (lockCursorOnPlay)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void OnDisable()
    {
        if (lockCursorOnPlay)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        HandleRotation(dt);
        HandleZoom(dt);
        HandleMovement(dt);

        ApplyTransform();

        // Esc 释放鼠标（方便在 Editor 里操作 UI）
        if (lockCursorOnPlay && Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void HandleMovement(float dt)
    {
        float h = Input.GetAxisRaw("Horizontal"); // A/D
        float v = Input.GetAxisRaw("Vertical");   // W/S

        float speed = moveSpeed;
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            speed *= shiftMultiplier;

        // 基于 yaw 计算平面 forward/right（锁定在 XZ 平面）
        Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 forward = yawRot * Vector3.forward;
        Vector3 right = yawRot * Vector3.right;
        
        Vector3 planarMove = (forward * v + right * h);
        if (planarMove.sqrMagnitude > 1f) planarMove.Normalize();

        // Q/E 升降（直接移动 pivot 的高度更直观，也可以只动相机高度）
        float up = 0f;
        if (Input.GetKey(KeyCode.E)) up += 1f;
        if (Input.GetKey(KeyCode.Q)) up -= 1f;

        Vector3 delta = planarMove * (speed * dt);
        delta.y += up * (verticalSpeed * dt);

        pivot += delta;
    }

    private void HandleRotation(float dt)
    {
        if (requireRightMouseToLook && !Input.GetMouseButton(1))
            return;

        float mx = Input.GetAxis("Mouse X");
        float my = Input.GetAxis("Mouse Y");

        yaw += mx * mouseSensitivity;
        pitch -= my * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    private void HandleZoom(float dt)
    {
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) < 0.0001f)
            return;

        // scroll>0 通常表示向前滚（推近）
        distance -= scroll * zoomSpeed * dt;
        distance = Mathf.Clamp(distance, minZoomDistance, maxZoomDistance);
    }

    private void ApplyTransform()
    {
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        transform.rotation = rot;

        // 相机在 pivot 的“后方”distance 处（沿 forward 反方向）
        transform.position = pivot - (rot * Vector3.forward) * distance;
    }

    private static float NormalizePitch(float x)
    {
        // 把 0~360 的欧拉角转成 -180~180，便于 clamp
        if (x > 180f) x -= 360f;
        return x;
    }
}