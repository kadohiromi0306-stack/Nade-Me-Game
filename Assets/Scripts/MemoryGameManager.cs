
using UnityEngine;
using UnityEngine.InputSystem;

public class MemoryGameManager : MonoBehaviour
{
    [Header("カードPrefab")]
    [SerializeField] private GameObject cardPrefab;

    [Header("配置設定")]
    [SerializeField] private int rowCount = 4;
    [SerializeField] private int columnCount = 4;
    [SerializeField] private float spacingX = 1.4f;
    [SerializeField] private float spacingZ = 2.4f;

    [Header("クリック設定")]
    [SerializeField] private Camera mainCamera;

    private void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        CreateCards();
    }

    private void Update()
    {
        if (Mouse.current == null || mainCamera == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            CheckCardClick();
        }
    }

    private void CheckCardClick()
    {
        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        Ray ray = mainCamera.ScreenPointToRay(mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            MemoryCard card =
                hit.collider.GetComponentInParent<MemoryCard>();

            if (card != null)
            {
                card.Flip();
            }
        }
    }

    private void CreateCards()
    {
        if (cardPrefab == null)
        {
            Debug.LogError("カードPrefabが設定されていません！");
            return;
        }

        float startX = -(columnCount - 1) * spacingX / 2f;
        float startZ = -(rowCount - 1) * spacingZ / 2f;

        for (int row = 0; row < rowCount; row++)
        {
            for (int column = 0; column < columnCount; column++)
            {
                Vector3 position = new Vector3(
                    startX + column * spacingX,
                    0f,
                    startZ + row * spacingZ
                );

                Instantiate(
                    cardPrefab,
                    position,
                    Quaternion.identity,
                    transform
                );
            }
        }
    }
}
