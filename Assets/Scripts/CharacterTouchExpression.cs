
using UnityEngine;
using UnityEngine.InputSystem;

public class CharacterTouchExpression : MonoBehaviour
{
    [Header("キャラクター画像")]
    [SerializeField] private GameObject normalImage;
    [SerializeField] private GameObject touchImage;
    [SerializeField] private GameObject smileImage;

    [Header("好感度")]
    [SerializeField] private AffectionSystem affectionSystem;
    [SerializeField] private float affectionPerSecond = 5f;

    [Header("笑顔設定")]
    [SerializeField] private float smileTriggerTime = 5f;
    [SerializeField] private float smileDuration = 3f;

    // 笑顔中かどうか（HeartSpawnerからも参照する）
    public static bool IsSmiling { get; private set; }

    private RectTransform touchArea;
    private Camera uiCamera;

    private float touchTimer;
    private float smileTimer;

    private void Start()
    {
        touchArea = GetComponent<RectTransform>();

        Canvas canvas = GetComponentInParent<Canvas>();

        if (canvas != null &&
            canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = canvas.worldCamera;
        }

        IsSmiling = false;
        UpdateExpression(false);
    }

    private void Update()
    {
        // 笑顔中は判定を完全に停止
        if (IsSmiling)
        {
            smileTimer -= Time.deltaTime;

            if (smileTimer <= 0f)
            {
                IsSmiling = false;
                touchTimer = 0f;
                UpdateExpression(false);
            }

            return;
        }

        bool isPressed = false;
        Vector2 pointerPosition = Vector2.zero;

        // マウス入力
        if (Mouse.current != null)
        {
            isPressed = Mouse.current.leftButton.isPressed;
            pointerPosition = Mouse.current.position.ReadValue();
        }

        // タッチ入力
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.isPressed)
        {
            isPressed = true;
            pointerPosition =
                Touchscreen.current.primaryTouch.position.ReadValue();
        }

        // 判定範囲内か確認
        bool isInside =
            RectTransformUtility.RectangleContainsScreenPoint(
                touchArea,
                pointerPosition,
                uiCamera
            );

        bool isTouching = isPressed && isInside;

        UpdateExpression(isTouching);

        if (isTouching)
        {
            // 撫でている時間を計測
            touchTimer += Time.deltaTime;

            // 好感度上昇
            if (affectionSystem != null)
            {
                affectionSystem.AddAffection(
                    affectionPerSecond * Time.deltaTime
                );
            }

            // 5秒経過したら笑顔
            if (touchTimer >= smileTriggerTime)
            {
                StartSmile();
            }
        }
        else
        {
            // 判定から外れたらカウントをリセット
            touchTimer = 0f;
        }
    }

    private void StartSmile()
    {
        IsSmiling = true;
        smileTimer = smileDuration;

        UpdateExpression(false);
    }

    private void UpdateExpression(bool touching)
    {
        if (IsSmiling)
        {
            if (normalImage != null)
                normalImage.SetActive(false);

            if (touchImage != null)
                touchImage.SetActive(false);

            if (smileImage != null)
                smileImage.SetActive(true);
        }
        else
        {
            if (normalImage != null)
                normalImage.SetActive(!touching);

            if (touchImage != null)
                touchImage.SetActive(touching);

            if (smileImage != null)
                smileImage.SetActive(false);
        }
    }
}
