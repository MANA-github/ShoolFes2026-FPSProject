using TMPro;
using UnityEngine;

public class MatchingUI : MonoBehaviour
{
    public TMP_Text matchingText;

    private float timer = 0f;
    private int dotCount = 0;

    void Update()
    {
        timer += Time.deltaTime;

        if (timer >= 0.5f)
        {
            timer = 0f;

            dotCount++;

            if (dotCount > 3)
            {
                dotCount = 0;
            }

            matchingText.text =
                "マッチング中" +
                new string('.', dotCount);
        }
    }
}