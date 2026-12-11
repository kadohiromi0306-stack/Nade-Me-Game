using UnityEngine;
using System.Collections;

public class Othello3DBoard : MonoBehaviour
{
    [Header("ボード設定")]
    [SerializeField] private Transform board;
    [SerializeField] private int boardSize = 8;

    [Header("盤面範囲の調整")]
    [SerializeField] private float boardWidth = 0f;
    [SerializeField] private float boardDepth = 0f;
    [SerializeField] private float offsetX = 0f;
    [SerializeField] private float offsetZ = 0f;

    [Header("高さ")]
    [SerializeField] private float stoneHeight = 0.1f;

    [Header("3D石の管理")]
    [SerializeField] private GameObject stonePrefab;
    [SerializeField] private Transform stonesParent;
    [SerializeField] private Camera mainCamera;

    private int[,] stoneColors = new int[8, 8];

    [Header("石の反転アニメーション")]
    [SerializeField] private float flipDuration = 0.35f;
    [SerializeField] private float flipHeight = 0.01f;

    [Header("石の反転エフェクト")]
    [SerializeField] private GameObject flipEffectPrefab;
    [SerializeField] private float effectHeight = 0.15f;
    [SerializeField] private float effectScale = 0.2f;

    private Coroutine[,] flipCoroutines = new Coroutine[8, 8];

    private GameObject[,] stoneObjects = new GameObject[8, 8];

    private Bounds boardBounds;

    private bool boundsCalculated = false;

    private void Start()
    {
        InitializeBoardView();
    }

    public void InitializeBoardView()
    {
        if (boundsCalculated)
            return;

        CalculateBoardBounds();

        if (mainCamera == null)
            mainCamera = Camera.main;

        boundsCalculated = true;
    }

    private void CalculateBoardBounds()
    {
        Renderer[] renderers = board.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogError("ボードのRendererが見つかりません！");
            return;
        }

        boardBounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            boardBounds.Encapsulate(renderer.bounds);
        }

        if (boardWidth <= 0f)
            boardWidth = boardBounds.size.x;

        if (boardDepth <= 0f)
            boardDepth = boardBounds.size.z;
    }

    public Vector3 GetCellPosition(int row, int col)
    {
        float cellWidth = boardWidth / boardSize;
        float cellDepth = boardDepth / boardSize;

        float x = boardBounds.center.x - boardWidth / 2f
                  + cellWidth * (col + 0.5f);

        float z = boardBounds.center.z + boardDepth / 2f
                  - cellDepth * (row + 0.5f);

        return new Vector3(
            x + offsetX,
            boardBounds.max.y + stoneHeight,
            z + offsetZ
        );
    }

    private void OnDrawGizmosSelected()
    {
        if (board == null) return;

        Renderer[] renderers = board.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }

        float width = boardWidth > 0f ? boardWidth : bounds.size.x;
        float depth = boardDepth > 0f ? boardDepth : bounds.size.z;

        float cellWidth = width / boardSize;
        float cellDepth = depth / boardSize;

        Gizmos.color = Color.green;

        for (int row = 0; row < boardSize; row++)
        {
            for (int col = 0; col < boardSize; col++)
            {
                float x = bounds.center.x - width / 2f
                          + cellWidth * (col + 0.5f);

                float z = bounds.center.z + depth / 2f
                          - cellDepth * (row + 0.5f);

                Vector3 position = new Vector3(
                    x + offsetX,
                    bounds.max.y + stoneHeight,
                    z + offsetZ
                );

                Gizmos.DrawWireCube(
                    position,
                    new Vector3(cellWidth * 0.9f, 0.02f, cellDepth * 0.9f)
                );
            }
        }
    }

    // 盤面上の石をすべて消す
    public void ClearStones()
    {
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (flipCoroutines[row, col] != null)
                {
                    StopCoroutine(flipCoroutines[row, col]);
                    flipCoroutines[row, col] = null;
                }

                if (stoneObjects[row, col] != null)
                {
                    Destroy(stoneObjects[row, col]);
                    stoneObjects[row, col] = null;
                }

                stoneColors[row, col] = 0;
            }
        }
    }

    // 指定した場所の石を更新する
    // color: 0 = 空、1 = 黒、2 = 白
    public void SetStone(int row, int col, int color)
    {
        if (color == 0)
        {
            if (flipCoroutines[row, col] != null)
            {
                StopCoroutine(flipCoroutines[row, col]);
                flipCoroutines[row, col] = null;
            }

            if (stoneObjects[row, col] != null)
            {
                Destroy(stoneObjects[row, col]);
                stoneObjects[row, col] = null;
            }

            stoneColors[row, col] = 0;
            return;
        }

        // 石が存在しない場合は新しく生成
        if (stoneObjects[row, col] == null)
        {
            stoneObjects[row, col] = Instantiate(
                stonePrefab,
                GetCellPosition(row, col),
                Quaternion.identity,
                stonesParent
            );

            stoneObjects[row, col].transform.rotation =
                color == 1
                ? Quaternion.Euler(0f, 0f, 0f)
                : Quaternion.Euler(0f, 0f, 180f);

            stoneColors[row, col] = color;
            return;
        }

        // 色が変わっていなければ何もしない
        if (stoneColors[row, col] == color)
            return;

        // すでに反転中なら停止
        if (flipCoroutines[row, col] != null)
        {
            StopCoroutine(flipCoroutines[row, col]);
        }

        stoneColors[row, col] = color;

        flipCoroutines[row, col] = StartCoroutine(
            FlipStone(row, col, color)
        );
    }

    private IEnumerator FlipStone(int row, int col, int color)
    {
        Transform stone = stoneObjects[row, col].transform;

        // キラキラエフェクトを再生
        if (flipEffectPrefab != null)
        {
            Vector3 effectPosition =
                GetCellPosition(row, col) + Vector3.up * effectHeight;

            GameObject effect = Instantiate(
                flipEffectPrefab,
                effectPosition,
                Quaternion.identity,
                stonesParent
            );

            effect.transform.localScale =
                Vector3.one * effectScale;

            Destroy(effect, 3f);
        }

        Vector3 startPosition = stone.position;
        Vector3 endPosition = GetCellPosition(row, col);

        float startZ = stone.eulerAngles.z;
        float targetZ = color == 1 ? 0f : 180f;

        float difference = Mathf.DeltaAngle(startZ, targetZ);

        // 必ず180度回転する
        if (Mathf.Abs(difference) < 1f)
            difference = color == 1 ? -180f : 180f;

        float elapsed = 0f;

        while (elapsed < flipDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / flipDuration);

            // なめらかな回転
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            float z = startZ + difference * smoothT;

            // 少し浮き上がって戻る
            float height = Mathf.Sin(t * Mathf.PI) * flipHeight;

            stone.position = startPosition + Vector3.up * height;

            stone.rotation = Quaternion.Euler(0f, 0f, z);

            yield return null;
        }

        // 最終位置と回転を確定
        stone.position = endPosition;

        stone.rotation = Quaternion.Euler(
            0f,
            0f,
            targetZ
        );

        flipCoroutines[row, col] = null;
    }

    // ゲームデータを3D盤面に反映する
    public void RefreshBoard(int[,] boardData)
    {
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                SetStone(row, col, boardData[row, col]);
            }
        }
    }

    public bool TryGetCellFromScreenPoint(
    Vector2 screenPoint,
    out int row,
    out int col)
    {
        row = -1;
        col = -1;

        if (mainCamera == null)
            return false;

        Ray ray = mainCamera.ScreenPointToRay(screenPoint);

        Plane boardPlane = new Plane(
            Vector3.up,
            new Vector3(0f, boardBounds.max.y, 0f)
        );

        if (!boardPlane.Raycast(ray, out float distance))
            return false;

        Vector3 hitPoint = ray.GetPoint(distance);

        float cellWidth = boardWidth / 8f;
        float cellDepth = boardDepth / 8f;

        float left = boardBounds.center.x
            - boardWidth / 2f + offsetX;

        float top = boardBounds.center.z
            + boardDepth / 2f + offsetZ;

        col = Mathf.FloorToInt((hitPoint.x - left) / cellWidth);
        row = Mathf.FloorToInt((top - hitPoint.z) / cellDepth);

        return row >= 0 && row < 8 && col >= 0 && col < 8;
    }

    // マスの壁エフェクト用の位置を取得
    public Vector3 GetCellEffectPosition(int row, int col)
    {
        Vector3 position = GetCellPosition(row, col);

        // 石の高さ分だけ下げ、盤面の少し上に配置する
        position.y -= stoneHeight;
        position.y += 0.01f;

        return position;
    }
}
