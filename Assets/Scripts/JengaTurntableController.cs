
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class JengaTurntableController : MonoBehaviour
{
    [Header("回転設定")]
    [SerializeField] private float rotationSpeed = 30f;

    private Rigidbody[] blocks;
    private bool[] originalKinematicStates;

    private Collider[] blockColliders;
    private bool[] originalColliderStates;

    private bool isRotating = false;

    private void Start()
    {
        // タワー内のRigidbodyを取得
        blocks = GetComponentsInChildren<Rigidbody>();

        originalKinematicStates = new bool[blocks.Length];

        // 各ブロックのColliderを取得
        List<Collider> colliderList = new List<Collider>();

        for (int i = 0; i < blocks.Length; i++)
        {
            originalKinematicStates[i] = blocks[i].isKinematic;

            Collider[] colliders = blocks[i].GetComponents<Collider>();

            foreach (Collider col in colliders)
            {
                colliderList.Add(col);
            }
        }

        blockColliders = colliderList.ToArray();
        originalColliderStates = new bool[blockColliders.Length];

        for (int i = 0; i < blockColliders.Length; i++)
        {
            originalColliderStates[i] = blockColliders[i].enabled;
        }
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        float direction = 0f;

        if (Keyboard.current.leftArrowKey.isPressed)
            direction = -1f;

        if (Keyboard.current.rightArrowKey.isPressed)
            direction = 1f;

        if (direction != 0f)
        {
            if (!isRotating)
                StartRotation();

            transform.Rotate(
                0f,
                direction * rotationSpeed * Time.deltaTime,
                0f,
                Space.Self
            );

            Physics.SyncTransforms();
        }
        else if (isRotating)
        {
            StopRotation();
        }
    }

    private void StartRotation()
    {
        isRotating = true;

        // ブロックの物理演算を停止
        foreach (Rigidbody rb in blocks)
        {
            if (rb == null) continue;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        // ブロック同士の衝突を停止
        foreach (Collider col in blockColliders)
        {
            if (col != null)
                col.enabled = false;
        }
    }

    private void StopRotation()
    {
        isRotating = false;

        // Colliderを元に戻す
        for (int i = 0; i < blockColliders.Length; i++)
        {
            if (blockColliders[i] != null)
                blockColliders[i].enabled = originalColliderStates[i];
        }

        Physics.SyncTransforms();

        // 物理演算を元に戻す
        for (int i = 0; i < blocks.Length; i++)
        {
            Rigidbody rb = blocks[i];

            if (rb == null) continue;

            rb.isKinematic = originalKinematicStates[i];

            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }
}
