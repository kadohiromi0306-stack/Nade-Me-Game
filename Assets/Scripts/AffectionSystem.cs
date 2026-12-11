
using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class AffectionSystem : MonoBehaviour
{
    [Header("好感度")]
    [SerializeField] private float affection = 0f;

    [Header("増減設定")]
    [SerializeField] private float changeSpeed = 10f;
    [SerializeField] private KeyCode increaseKey = KeyCode.Space;
    [SerializeField] private KeyCode decreaseKey = KeyCode.Z;

    [Header("表示")]
    [SerializeField] private TMP_Text affectionText;

    [Header("数字のアニメーション")]
    [SerializeField] private float shrinkScale = 0.85f;
    [SerializeField] private float animationDuration = 0.12f;

    [Header("ハートゲージ")]
    [SerializeField] private Image[] heartFills;

    [Header("ゲージ切り替え")]
    [SerializeField] private GameObject normalGauge;
    [SerializeField] private GameObject negativeGauge;

    [Header("マイナス用ハート")]
    [SerializeField] private Image[] negativeHeartFills;

    [Header("ミニゲーム解放")]
    [SerializeField] private GameObject miniGameButton;
    [SerializeField] private float unlockAffection = 50f;

    private Vector3 originalScale;
    private Coroutine scaleCoroutine;
    private int previousValue;

    private bool miniGameUnlocked = false;

    private void Start()
    {
        originalScale = affectionText.transform.localScale;

        // 保存データがあれば復元
        if (GameStateData.HasSavedData)
        {
            affection = GameStateData.Affection;
            miniGameUnlocked = GameStateData.MiniGameUnlocked;
        }
        else
        {
            miniGameUnlocked = affection >= unlockAffection;
        }

        previousValue = Mathf.FloorToInt(affection);

        UpdateText();
        UpdateHeartFills();
        miniGameButton.SetActive(miniGameUnlocked);
    }

    private void Update()
    {
        if (miniGameUnlocked)
            return;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.spaceKey.isPressed)
            AddAffection(changeSpeed * Time.deltaTime);

        if (Keyboard.current.zKey.isPressed)
            AddAffection(-changeSpeed * Time.deltaTime);
    }

    public void AddAffection(float amount)
    {
        if (miniGameUnlocked)
            return;

        affection = Mathf.Clamp(affection + amount, -100f, 100f);

        UpdateHeartFills();
        UpdateMiniGameUnlock();

        int currentValue = Mathf.FloorToInt(affection);

        if (currentValue != previousValue)
        {
            previousValue = currentValue;
            UpdateText();

            if (scaleCoroutine != null)
                StopCoroutine(scaleCoroutine);

            scaleCoroutine = StartCoroutine(ScaleAnimation());
        }
    }

    private void UpdateMiniGameUnlock()
    {
        if (!miniGameUnlocked && affection >= unlockAffection)
        {
            miniGameUnlocked = true;
            miniGameButton.SetActive(true);
        }
    }

    // 保存処理
    public void SaveState()
    {
        GameStateData.Affection = affection;
        GameStateData.MiniGameUnlocked = miniGameUnlocked;
    }

    private void UpdateText()
    {
        affectionText.text = Mathf.FloorToInt(affection).ToString();
    }

    private IEnumerator ScaleAnimation()
    {
        float halfDuration = animationDuration / 2f;
        Vector3 smallScale = originalScale * shrinkScale;

        float timer = 0f;

        while (timer < halfDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / halfDuration);

            affectionText.transform.localScale =
                Vector3.Lerp(originalScale, smallScale, t);

            yield return null;
        }

        timer = 0f;

        while (timer < halfDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / halfDuration);

            affectionText.transform.localScale =
                Vector3.Lerp(smallScale, originalScale, t);

            yield return null;
        }

        affectionText.transform.localScale = originalScale;
        scaleCoroutine = null;
    }

    private void UpdateHeartFills()
    {
        float positive = Mathf.Clamp01(affection / 100f);
        float positiveTotal = positive * heartFills.Length;

        for (int i = 0; i < heartFills.Length; i++)
        {
            heartFills[i].fillAmount =
                Mathf.Clamp01(positiveTotal - i);
        }

        float negative = Mathf.Clamp01(-affection / 100f);
        float negativeTotal = negative * negativeHeartFills.Length;

        for (int i = 0; i < negativeHeartFills.Length; i++)
        {
            int reverseIndex = negativeHeartFills.Length - 1 - i;

            negativeHeartFills[reverseIndex].fillAmount =
                Mathf.Clamp01(negativeTotal - i);
        }

        normalGauge.SetActive(affection >= 0f);
        negativeGauge.SetActive(affection < 0f);
    }
}
