
using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleManager : MonoBehaviour
{
    // STARTボタン
    public void StartGame()
    {
        SceneManager.LoadScene("NadeMeScene");
    }

    // EXITボタン
    public void ExitGame()
    {
        Application.Quit();
    }
}
