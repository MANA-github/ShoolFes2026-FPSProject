using UnityEngine;

public class TitleButton : MonoBehaviour
{
    public void StartGame()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("GameManagerが存在しません");
            return;
        }

        GameManager.Instance.GoToLobby();
    }

    public void QuitGame()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("GameManagerが存在しません");
            return;
        }

        GameManager.Instance.QuitGame();
    }
}