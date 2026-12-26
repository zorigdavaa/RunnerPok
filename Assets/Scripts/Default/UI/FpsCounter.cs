using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FpsCounter : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI fpsDisplay;
    [SerializeField] private float showFpsTime = 1f;

    private float elapsedTime;
    private int frameCount;

    private void Update()
    {
        elapsedTime += Time.unscaledDeltaTime;
        frameCount++;

        if (elapsedTime >= showFpsTime)
        {
            float fps = frameCount / elapsedTime;

            fpsDisplay.text = $"{fps:F0} FPS";

            elapsedTime = 0f;
            frameCount = 0;
            fpsDisplay.color = fps >= 50 ? Color.green :
                   fps >= 30 ? Color.yellow :
                   Color.red;
        }
    }
}
