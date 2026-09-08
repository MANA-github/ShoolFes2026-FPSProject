using UnityEngine;

public class LobbyButton : MonoBehaviour
{
    public void StartMatch()
    {
        GameManager.Instance.StartMatch();
    }

    public void BackToTitle()
    {
        GameManager.Instance.GoToTitle();
    }
}