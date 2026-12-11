
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class ReturnToMainScene : MonoBehaviour
{
    [SerializeField] private string mainSceneName = "NadeMe";

    private bool isLoading = false;

    public void ReturnToMain()
    {
        if (isLoading) return;

        StartCoroutine(ReturnCoroutine());
    }

    private IEnumerator ReturnCoroutine()
    {
        isLoading = true;

        AsyncOperation operation =
            SceneManager.LoadSceneAsync(mainSceneName);

        yield return operation;
    }
}
