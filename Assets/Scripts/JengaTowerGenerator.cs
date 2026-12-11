
using UnityEngine;
using System.Collections;

public class JengaTowerGenerator : MonoBehaviour
{
    [Header("ブロックPrefab")]
    [SerializeField] private GameObject blockPrefab;

    [Header("タワー設定")]
    [SerializeField] private int layerCount = 18;
    [SerializeField] private int blocksPerLayer = 3;

    [Header("ブロックサイズ")]
    [SerializeField] private float blockLength = 1.5f;
    [SerializeField] private float blockHeight = 0.5f;
    [SerializeField] private float blockWidth = 0.5f;

    [Header("自動配置設定")]
    [SerializeField] private float placementSpeed = 3f;

    private int nextLayer;
    private int placedCount = 0;

    private void Start()
    {
        GenerateTower();

        // 最初に積む段は既存タワーの次の段
        nextLayer = layerCount;
    }

    private void GenerateTower()
    {
        if (blockPrefab == null)
        {
            Debug.LogError("Block Prefabが設定されていません！");
            return;
        }

        for (int layer = 0; layer < layerCount; layer++)
        {
            bool rotated = layer % 2 == 1;

            for (int i = 0; i < blocksPerLayer; i++)
            {
                GameObject block = Instantiate(blockPrefab, transform);

                Rigidbody rb = block.GetComponent<Rigidbody>();

                if (rb != null)
                    rb.isKinematic = true;

                Vector3 position = GetBlockLocalPosition(layer, i, rotated);

                block.transform.localPosition = position;

                block.transform.localRotation =
                    Quaternion.Euler(0, rotated ? 90f : 0f, 0);
            }
        }

        StartCoroutine(EnablePhysics());
    }

    // ブロックの配置位置を計算
    private Vector3 GetBlockLocalPosition(int layer, int index, bool rotated)
    {
        float gap = 0f;
        float offset = (index - 1) * (blockWidth + gap);

        if (!rotated)
        {
            return new Vector3(
                0f,
                layer * blockHeight + blockHeight / 2f,
                offset
            );
        }
        else
        {
            return new Vector3(
                offset,
                layer * blockHeight + blockHeight / 2f,
                0f
            );
        }
    }

    // 引き抜いたブロックを最上段に配置
    public void PlaceBlockOnTop(GameObject block)
    {
        StartCoroutine(PlaceBlockCoroutine(block));
    }

    private IEnumerator PlaceBlockCoroutine(GameObject block)
    {
        if (block == null)
            yield break;

        bool rotated = nextLayer % 2 == 1;

        Vector3 targetLocalPosition =
            GetBlockLocalPosition(nextLayer, placedCount, rotated);

        Quaternion targetLocalRotation =
            Quaternion.Euler(0f, rotated ? 90f : 0f, 0f);

        Vector3 targetWorldPosition =
            transform.TransformPoint(targetLocalPosition);

        Quaternion targetWorldRotation =
            transform.rotation * targetLocalRotation;

        Rigidbody rb = block.GetComponent<Rigidbody>();

        Collider[] colliders = block.GetComponentsInChildren<Collider>();

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // 移動中は衝突を無効にする
        foreach (Collider col in colliders)
            col.enabled = false;

        float progress = 0f;

        Vector3 startPosition = block.transform.position;
        Quaternion startRotation = block.transform.rotation;

        while (progress < 1f)
        {
            progress += Time.deltaTime * placementSpeed;

            float t = Mathf.SmoothStep(0f, 1f, progress);

            block.transform.position =
                Vector3.Lerp(startPosition, targetWorldPosition, t);

            block.transform.rotation =
                Quaternion.Slerp(startRotation, targetWorldRotation, t);

            yield return null;
        }

        block.transform.SetParent(transform, true);

        block.transform.localPosition = targetLocalPosition;
        block.transform.localRotation = targetLocalRotation;

        foreach (Collider col in colliders)
            col.enabled = true;

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }

        placedCount++;

        Debug.Log("最上段にブロックを配置しました！");

        // 3本積んだら次の段へ
        if (placedCount >= blocksPerLayer)
        {
            placedCount = 0;
            nextLayer++;

            Debug.Log("次の段に進みます！");
        }
    }

    private System.Collections.IEnumerator EnablePhysics()
    {
        yield return new WaitForFixedUpdate();

        Rigidbody[] bodies = GetComponentsInChildren<Rigidbody>();

        foreach (Rigidbody rb in bodies)
        {
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            // 衝突判定を安定させる
            rb.collisionDetectionMode =
                CollisionDetectionMode.ContinuousSpeculative;

            // 物理演算の精度を上げる
            rb.solverIterations = 20;
            rb.solverVelocityIterations = 20;

            // 回転速度を制限
            rb.maxAngularVelocity = 3f;

            // 少しの衝撃で動きにくくする
            rb.linearDamping = 0.5f;
            rb.angularDamping = 2f;

            rb.isKinematic = false;
        }
    }
}
