using UnityEngine;
using ZPackage;

/// <summary>How far through the level's sections the player is.</summary>
public class LevelProgress : MonoBehaviour
{
    [SerializeField] RectTransform fill;
    float shown;

    void Update()
    {
        var level = LevelSpawner.Instance.LastInstLvl;
        if (!level || level.Sections.Count == 0) return;
        float target = GameManager.Instance.State == GameState.LevelCompleted ? 1 : (float)level.SecIDX / level.Sections.Count;
        shown = Mathf.Lerp(shown, Mathf.Max(0.06f, target), 1 - Mathf.Exp(-4 * Time.deltaTime));
        fill.anchorMax = new Vector2(shown, 1);
    }
}
