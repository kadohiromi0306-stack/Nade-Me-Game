
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class HeartSpawner : MonoBehaviour
{
    [Header("ハート")]
    [SerializeField] private GameObject heartPrefab;

    [Header("生成先")]
    [SerializeField] private RectTransform canvasRect;

    [Header("出現設定")]
    [SerializeField] private float minSize = 0.6f;
    [SerializeField] private float maxSize = 1.3f;
    [SerializeField] private float duration = 0.55f;

    [Header("飛び散り設定")]
    [SerializeField] private float minSpeed = 180f;
    [SerializeField] private float maxSpeed = 350f;

    [Header("複数出現")]
    [SerializeField] private float multipleChance = 0.2f;

    [Header("撫でる設定")]
    [SerializeField] private float spawnInterval = 0.12f;

    private RectTransform touchArea;
    private Camera uiCamera;
    private Coroutine spawnCoroutine;
    private bool wasTouching;

    private void Start()
    {
        touchArea = GetComponent<RectTransform>();

        Canvas canvas = GetComponentInParent<Canvas>();

        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = canvas.worldCamera;
        }
    }

    private void Update()
    {
        bool isPressed = false;
        Vector2 pointerPosition = Vector2.zero;

        // マウス
        if (Mouse.current != null)
        {
            isPressed = Mouse.current.leftButton.isPressed;
            pointerPosition = Mouse.current.position.ReadValue();
        }

        // タッチ
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.isPressed)
        {
            isPressed = true;
            pointerPosition =
                Touchscreen.current.primaryTouch.position.ReadValue();
        }

        bool isInside = RectTransformUtility.RectangleContainsScreenPoint(
            touchArea,
            pointerPosition,
            uiCamera
        );

        bool isTouching =
            !CharacterTouchExpression.IsSmiling &&
            isPressed &&
            isInside;

        if (isTouching && !wasTouching)
        {
            spawnCoroutine = StartCoroutine(SpawnWhileTouching());
        }
        else if (!isTouching && wasTouching)
        {
            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }
        }

        wasTouching = isTouching;
    }

    private IEnumerator SpawnWhileTouching()
    {
        while (true)
        {
            Vector2 screenPosition = GetPointerPosition();
            SpawnHeart(screenPosition);

            yield return new WaitForSeconds(spawnInterval);
        }
    }

    private Vector2 GetPointerPosition()
    {
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.isPressed)
        {
            return Touchscreen.current.primaryTouch.position.ReadValue();
        }

        if (Mouse.current != null)
        {
            return Mouse.current.position.ReadValue();
        }

        return Vector2.zero;
    }

    private void SpawnHeart(Vector2 screenPosition)
    {
        if (heartPrefab == null || canvasRect == null)
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPosition,
            uiCamera,
            out Vector2 localPosition
        );

        int count = Random.value < multipleChance ? 3 : 1;

        for (int i = 0; i < count; i++)
        {
            GameObject heart = Instantiate(heartPrefab, canvasRect);

            RectTransform rect = heart.GetComponent<RectTransform>();

            rect.anchoredPosition = localPosition;

            float size = Random.Range(minSize, maxSize);
            rect.localScale = Vector3.one * size;

            StartCoroutine(HeartAnimation(heart));
        }
    }

    private IEnumerator HeartAnimation(GameObject heart)
    {
        RectTransform rect = heart.GetComponent<RectTransform>();

        float speed = Random.Range(minSpeed, maxSpeed);
        Vector2 direction = Random.insideUnitCircle.normalized;

        float timer = 0f;

        while (timer < duration)
        {
            if (heart == null)
                yield break;

            timer += Time.deltaTime;

            rect.anchoredPosition += direction * speed * Time.deltaTime;

            float alpha = 1f - timer / duration;

            CanvasGroup group = heart.GetComponent<CanvasGroup>();

            if (group != null)
            {
                group.alpha = alpha;
            }

            yield return null;
        }

        if (heart != null)
            Destroy(heart);
    }
}
