
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

public class WindowClose : MonoBehaviour,
    IPointerClickHandler,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("ウィンドウ")]
    [SerializeField] private RectTransform window;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("縮小先")]
    [SerializeField] private RectTransform mainWindowCenter;

    [Header("×画像")]
    [SerializeField] private Image normalImage;
    [SerializeField] private Image hoverImage;

    [Header("開く処理")]
    [SerializeField] private WindowOpen openController;

    [Header("アニメーション")]
    [SerializeField] private float closeDuration = 0.4f;

    [Header("クリック音")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip clickSound;

    private bool isClosing = false;
    private Coroutine closeCoroutine;

    private Vector3 savedPosition;

    public void SaveState()
    {
        if (window == null) return;

        savedPosition = window.position;
    }


    public void RestoreState()
    {
        isClosing = false;

        if (closeCoroutine != null)
        {
            StopCoroutine(closeCoroutine);
            closeCoroutine = null;
        }

        if (window != null)
            savedPosition = window.position;

        // 通常画像に戻す
        if (normalImage != null)
            normalImage.enabled = true;

        // ホバー画像を非表示にする
        if (hoverImage != null)
            hoverImage.enabled = false;
    }

    private void OnEnable()
    {
        if (normalImage != null)
            normalImage.enabled = true;

        if (hoverImage != null)
            hoverImage.enabled = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isClosing) return;

        if (audioSource != null && clickSound != null)
            audioSource.PlayOneShot(clickSound);

        closeCoroutine = StartCoroutine(CloseAnimation());
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isClosing) return;

        if (normalImage != null)
            normalImage.enabled = false;

        if (hoverImage != null)
            hoverImage.enabled = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isClosing) return;

        if (normalImage != null)
            normalImage.enabled = true;

        if (hoverImage != null)
            hoverImage.enabled = false;
    }

    private IEnumerator CloseAnimation()
    {
        isClosing = true;

        Vector3 startPosition = window.position;
        savedPosition = startPosition;

        if (openController != null)
            openController.SaveWindowPosition(savedPosition);

        Vector3 startScale = window.localScale;

        Vector3[] corners = new Vector3[4];
        mainWindowCenter.GetWorldCorners(corners);

        Vector3 targetPosition =
            (corners[0] + corners[2]) / 2f;

        float timer = 0f;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        while (timer < closeDuration)
        {
            timer += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(timer / closeDuration);
            float smooth = Mathf.SmoothStep(0f, 1f, t);

            window.position = Vector3.Lerp(
                startPosition, targetPosition, smooth);

            window.localScale = Vector3.Lerp(
                startScale, Vector3.zero, smooth);

            canvasGroup.alpha = 1f - smooth;

            yield return null;
        }

        window.gameObject.SetActive(false);
        closeCoroutine = null;
    }
}
