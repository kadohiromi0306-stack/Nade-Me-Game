
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class JengaBlockSelector : MonoBehaviour
{
    private JengaBlock selectedBlock;
    private Camera mainCamera;

    [Header("自動配置設定")]
    [SerializeField] private JengaTowerGenerator towerGenerator;
    [SerializeField] private float pullOutDistance = 1.2f;

    private bool isPlacing = false;

    // ドラッグ用
    private Rigidbody draggingRigidbody;
    private Transform draggingTransform;

    private Vector3 dragStartPosition;
    private Vector3 dragOffset;

    private bool isDragging;

    private bool originalIsKinematic;
    private bool originalUseGravity;

    private void Start()
    {
        mainCamera = Camera.main;

        if (towerGenerator == null)
        {
            towerGenerator =
                FindFirstObjectByType<JengaTowerGenerator>();
        }
    }

    private void Update()
    {
        if (Mouse.current == null || mainCamera == null)
            return;

        if (isPlacing)
            return;

        // 左クリックした瞬間
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            StartSelection(Mouse.current.position.ReadValue());
        }

        // 左クリックを押している間
        if (Mouse.current.leftButton.isPressed && isDragging)
        {
            DragBlock(Mouse.current.position.ReadValue());
        }

        // 左クリックを離した瞬間
        if (Mouse.current.leftButton.wasReleasedThisFrame && isDragging)
        {
            EndDrag();
        }
    }

    // ブロック選択
    private void StartSelection(Vector2 screenPosition)
    {
        if (isPlacing)
            return;

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            JengaBlock block =
                hit.collider.GetComponentInParent<JengaBlock>();

            if (block == null)
                return;

            if (selectedBlock != null)
                selectedBlock.Deselect();

            selectedBlock = block;
            selectedBlock.Select();

            Debug.Log("ブロックを選択しました！");

            BeginDrag(block, hit.point);
        }
    }

    // ドラッグ開始
    private void BeginDrag(JengaBlock block, Vector3 hitPoint)
    {
        draggingTransform = block.transform;
        draggingRigidbody = block.GetComponent<Rigidbody>();

        if (draggingRigidbody == null)
        {
            Debug.LogWarning("ブロックにRigidbodyがありません！");
            return;
        }

        originalIsKinematic = draggingRigidbody.isKinematic;
        originalUseGravity = draggingRigidbody.useGravity;

        // つかんでいる間は物理演算を停止
        draggingRigidbody.linearVelocity = Vector3.zero;
        draggingRigidbody.angularVelocity = Vector3.zero;

        draggingRigidbody.isKinematic = true;
        draggingRigidbody.useGravity = false;

        dragStartPosition = draggingTransform.position;
        dragOffset = dragStartPosition - hitPoint;

        isDragging = true;
    }

    // ブロックを引き抜く
    private void DragBlock(Vector2 screenPosition)
    {
        if (draggingTransform == null || isPlacing)
            return;

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);

        Plane movePlane = new Plane(
            Vector3.up,
            new Vector3(0f, dragStartPosition.y, 0f)
        );

        if (movePlane.Raycast(ray, out float distance))
        {
            Vector3 mouseWorldPosition = ray.GetPoint(distance);

            Vector3 targetPosition =
                mouseWorldPosition + dragOffset;

            targetPosition.y = dragStartPosition.y;

            draggingRigidbody.MovePosition(targetPosition);

            // 引き抜いた距離を確認
            float pulledDistance = Vector3.Distance(
                dragStartPosition,
                targetPosition
            );

            // 一定距離を超えたら自動配置
            if (pulledDistance >= pullOutDistance)
            {
                StartCoroutine(FinishPullOut());
            }
        }
    }

    // 手動でドラッグを終了した場合
    private void EndDrag()
    {
        if (draggingRigidbody != null)
        {
            draggingRigidbody.isKinematic = originalIsKinematic;
            draggingRigidbody.useGravity = originalUseGravity;

            if (!originalIsKinematic)
            {
                draggingRigidbody.linearVelocity = Vector3.zero;
                draggingRigidbody.angularVelocity = Vector3.zero;
            }
        }

        draggingRigidbody = null;
        draggingTransform = null;
        isDragging = false;

        Debug.Log("ドラッグを終了しました！");
    }

    // 自動配置
    private IEnumerator FinishPullOut()
    {
        if (isPlacing || draggingTransform == null)
            yield break;

        isPlacing = true;

        GameObject block = draggingTransform.gameObject;

        // ドラッグを終了
        draggingRigidbody.isKinematic = true;
        draggingRigidbody.useGravity = false;

        draggingRigidbody = null;
        draggingTransform = null;
        isDragging = false;

        // 最上段に配置
        if (towerGenerator != null)
        {
            towerGenerator.PlaceBlockOnTop(block);
        }
        else
        {
            Debug.LogError("JengaTowerGeneratorが見つかりません！");
        }

        yield return new WaitForSeconds(2f);

        isPlacing = false;
    }
}
