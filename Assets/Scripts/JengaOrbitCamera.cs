
using UnityEngine;
using UnityEngine.InputSystem;

public class JengaOrbitCamera : MonoBehaviour
{
    [Header("注視する中心")]
    [SerializeField] private Transform target;

    [Header("カメラ設定")]
    [SerializeField] private float distance = 8f;
    [SerializeField] private float minDistance = 3f;
    [SerializeField] private float maxDistance = 15f;

    [Header("マウス感度")]
    [SerializeField] private float rotationSpeed = 0.2f;
    [SerializeField] private float zoomSpeed = 2f;

    [Header("上下角度")]
    [SerializeField] private float minVerticalAngle = 10f;
    [SerializeField] private float maxVerticalAngle = 80f;

    private float horizontalAngle = 0f;
    private float verticalAngle = 25f;

    private void LateUpdate()
    {
        if (target == null || Mouse.current == null)
            return;

        // マウスドラッグでカメラ回転
        if (Mouse.current.rightButton.isPressed)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            horizontalAngle += mouseDelta.x * rotationSpeed;
            verticalAngle -= mouseDelta.y * rotationSpeed;

            verticalAngle = Mathf.Clamp(
                verticalAngle,
                minVerticalAngle,
                maxVerticalAngle
            );
        }

        // マウスホイールでズーム
        float scroll = Mouse.current.scroll.ReadValue().y;

        distance -= scroll * zoomSpeed * 0.01f;

        distance = Mathf.Clamp(
            distance,
            minDistance,
            maxDistance
        );

        // カメラ位置と向きを更新
        Quaternion rotation = Quaternion.Euler(
            verticalAngle,
            horizontalAngle,
            0f
        );

        Vector3 position =
            target.position - rotation * Vector3.forward * distance;

        transform.position = position;
        transform.rotation = rotation;
    }
}
