
using UnityEngine;
using System.Collections;

public class WindowOpen : MonoBehaviour
{
    [Header("ウィンドウ")]
    [SerializeField] private RectTransform window;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private WindowClose closeController;

    [Header("ボタン")]
    [SerializeField] private RectTransform openButton;

    [Header("保存設定")]
    [SerializeField] private string saveId = "SettingsWindow";

    [Header("アニメーション設定")]
    [SerializeField] private float animationDuration = 0.4f;
    [SerializeField] private float startScale = 0.05f;

    private Coroutine animationCoroutine;

    private Vector3 savedWindowPosition;
    private Vector3 savedWindowScale;
    private bool savedWindowActive;
    private float savedAlpha;
    private bool savedInteractable;
    private bool savedBlocksRaycasts;

    private void Start()
    {
        if (GameStateData.HasSavedData)
        {
            RestoreState();
        }
        else
        {
            SaveState();
        }
    }


    public void SaveState()
    {
        if (window == null || canvasGroup == null) return;

        // ウィンドウが開いているときだけ、
        // 本来の位置と大きさを更新する
        if (window.gameObject.activeSelf)
        {
            savedWindowPosition = window.position;
            savedWindowScale = window.localScale;
        }

        // 開閉状態と透明度などは常に保存
        savedWindowActive = window.gameObject.activeSelf;

        savedAlpha = canvasGroup.alpha;
        savedInteractable = canvasGroup.interactable;
        savedBlocksRaycasts = canvasGroup.blocksRaycasts;

        GameStateData.SaveOpen(saveId, new GameStateData.OpenData
        {
            position = savedWindowPosition,
            scale = savedWindowScale,
            active = savedWindowActive,
            alpha = savedAlpha,
            interactable = savedInteractable,
            blocksRaycasts = savedBlocksRaycasts
        });
    }


    public void RestoreState()
    {
        if (window == null || canvasGroup == null) return;

        if (!GameStateData.TryLoadOpen(
            saveId, out GameStateData.OpenData data))
        {
            SaveState();
            return;
        }

        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }

        savedWindowPosition = data.position;
        savedWindowScale = data.scale;
        savedWindowActive = data.active;
        savedAlpha = data.alpha;
        savedInteractable = data.interactable;
        savedBlocksRaycasts = data.blocksRaycasts;

        window.gameObject.SetActive(savedWindowActive);

        window.position = savedWindowPosition;
        window.localScale = savedWindowScale;

        canvasGroup.alpha = savedAlpha;
        canvasGroup.interactable = savedInteractable;
        canvasGroup.blocksRaycasts = savedBlocksRaycasts;
    }

    public void ToggleWindow()
    {
        if (animationCoroutine != null) return;

        if (window.gameObject.activeSelf)
            animationCoroutine = StartCoroutine(CloseToButton());
        else
            animationCoroutine = StartCoroutine(OpenFromButton());
    }

    private IEnumerator OpenFromButton()
    {
        window.gameObject.SetActive(true);

        Vector3 startPosition = openButton.position;

        window.position = startPosition;
        window.localScale = Vector3.one * startScale;

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        float timer = 0f;

        while (timer < animationDuration)
        {
            timer += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(timer / animationDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            window.position = Vector3.Lerp(
                startPosition, savedWindowPosition, eased);

            window.localScale = Vector3.Lerp(
                Vector3.one * startScale, savedWindowScale, eased);

            canvasGroup.alpha = eased;

            yield return null;
        }

        window.position = savedWindowPosition;
        window.localScale = savedWindowScale;

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        animationCoroutine = null;
        SaveState();
    }

    private IEnumerator CloseToButton()
    {
        savedWindowPosition = window.position;
        savedWindowScale = window.localScale;

        Vector3 startPosition = window.position;
        Vector3 targetPosition = openButton.position;

        Vector3 startScale = window.localScale;
        Vector3 targetScale =
            Vector3.one * startScale.x * this.startScale;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        float timer = 0f;

        while (timer < animationDuration)
        {
            timer += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(timer / animationDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            window.position = Vector3.Lerp(
                startPosition, targetPosition, eased);

            window.localScale = Vector3.Lerp(
                startScale, targetScale, eased);

            canvasGroup.alpha = 1f - eased;

            yield return null;
        }

        window.position = targetPosition;
        window.localScale = targetScale;
        canvasGroup.alpha = 0f;

        window.gameObject.SetActive(false);

        animationCoroutine = null;
        SaveState();
    }

    public void SaveWindowPosition(Vector3 position)
    {
        savedWindowPosition = position;
    }
}
