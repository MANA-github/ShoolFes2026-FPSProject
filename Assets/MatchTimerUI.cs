using TMPro;
using UnityEngine;

public class MatchTimerUI : MonoBehaviour
{
    public TMP_Text timerText;


    void Update()
    {
        if (UdpNetworkClient.Instance == null)
        {
            return;
        }


        if (UdpNetworkClient.Instance.IsOfflineTest)
        {
            timerText.text = "TEST MODE";
            return;
        }
        float remaining =
            UdpNetworkClient.Instance.RemainingTime;


        int totalSeconds =
            Mathf.CeilToInt(remaining);


        int minutes =
            totalSeconds / 60;

        int seconds =
            totalSeconds % 60;


        timerText.text =
            $"{minutes:00}:{seconds:00}" + (UdpNetworkClient.Instance.FlagsActive ? "\nCAPTURE ENEMY FLAG!" : "");
    }
}