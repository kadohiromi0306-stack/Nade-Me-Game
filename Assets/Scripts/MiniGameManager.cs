
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class MiniGameManager : MonoBehaviour
{
    [Header("Scene設定")]
    [SerializeField] private string mainSceneName = "NadeMe";
    [SerializeField] private string othelloSceneName = "OthelloScene";

    private bool isLoading = false;

    // オセロを開く
    public void OpenOthello()
    {
        if (isLoading) return;

        StartCoroutine(OpenOthelloCoroutine());
    }

    private IEnumerator OpenOthelloCoroutine()
    {
        isLoading = true;

        // NadeMeの状態を一時保存
        GameStateData.Save();

        // オセロSceneへ移動
        AsyncOperation operation =
            SceneManager.LoadSceneAsync(othelloSceneName);

        yield return operation;

        isLoading = false;
    }

    // NadeMeに戻る
    public void CloseOthello()
    {
        if (isLoading) return;

        StartCoroutine(CloseOthelloCoroutine());
    }

    private IEnumerator CloseOthelloCoroutine()
    {
        isLoading = true;

        // NadeMe Sceneへ戻る
        AsyncOperation operation =
            SceneManager.LoadSceneAsync(mainSceneName);

        yield return operation;

        // NadeMe側で保存データを復元する
        GameStateData.Load();

        isLoading = false;
    }
}
