using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);
    }

    public void GoToTitle()
    {
        SceneManager.LoadScene("Title");
    }

    public void GoToLobby()
    {
        SceneManager.LoadScene("Lobby");
    }

    public void StartMatch()
    {
        SceneManager.LoadScene("Map_2v2_FPS_Greybox(ver1.1)");
    }

    public void QuitGame()
    {
        Debug.Log("ゲームを終了します");

        Application.Quit();
    }
}