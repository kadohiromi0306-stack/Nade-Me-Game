
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AudioSettings : MonoBehaviour
{
    [Header("BGM")]
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private TMP_Text bgmText;

    [Header("SE")]
    [SerializeField] private Slider seSlider;
    [SerializeField] private TMP_Text seText;

    private void Start()
    {
        bgmSlider.minValue = 0;
        bgmSlider.maxValue = 100;
        bgmSlider.wholeNumbers = true;

        seSlider.minValue = 0;
        seSlider.maxValue = 100;
        seSlider.wholeNumbers = true;

        // 保存データがあれば復元、なければ100
        if (GameStateData.HasSavedData)
        {
            bgmSlider.value = GameStateData.BGMVolume;
            seSlider.value = GameStateData.SEVolume;
        }
        else
        {
            bgmSlider.value = 100;
            seSlider.value = 100;
        }

        bgmSlider.onValueChanged.AddListener(UpdateBGM);
        seSlider.onValueChanged.AddListener(UpdateSE);

        UpdateBGM(bgmSlider.value);
        UpdateSE(seSlider.value);
    }

    private void UpdateBGM(float value)
    {
        bgmText.text = Mathf.RoundToInt(value) + "%";
        GameStateData.BGMVolume = value;
    }

    private void UpdateSE(float value)
    {
        seText.text = Mathf.RoundToInt(value) + "%";
        GameStateData.SEVolume = value;
    }
}
