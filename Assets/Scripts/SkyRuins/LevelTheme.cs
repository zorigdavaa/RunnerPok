using System.Collections.Generic;
using UnityEngine;

/// <summary>Sky, light, sea, road colour and scenery for a level. Assign one on a Level, or leave empty for the default.</summary>
[CreateAssetMenu(fileName = "LevelTheme", menuName = "ScriptableObjects/LevelTheme")]
public class LevelTheme : ScriptableObject
{
    [Header("Sky")]
    public Material skyMaterial;
    public Color skyTop = new Color(0.18f, 0.52f, 0.90f);
    public Color skyMiddle = new Color(0.50f, 0.80f, 0.97f);
    public Color horizon = new Color(0.86f, 0.95f, 0.98f);
    [Header("Sun")]
    public Color sunColor = new Color(1f, 0.95f, 0.86f);
    public float sunIntensity = 0.88f;
    public Vector3 sunAngles = new Vector3(48f, -38f, 0f);
    [Tooltip("Where the sun disc is drawn, so it can sit ahead of the runner while the light comes from the side.")]
    public Vector3 sunDiscDirection = new Vector3(0.35f, 0.42f, 0.84f);
    [Tooltip("Closer to 1 is smaller.")]
    [Range(0.98f, 0.9999f)] public float sunSize = 0.9995f;
    [Range(0, 1)] public float stars = 0f;
    [Header("Ambient")]
    public Color ambientSky = new Color(0.20f, 0.25f, 0.34f);
    public Color ambientEquator = new Color(0.22f, 0.24f, 0.28f);
    public Color ambientGround = new Color(0.20f, 0.17f, 0.15f);
    [Header("Fog (matches the horizon)")]
    public float fogStart = 70f;
    public float fogEnd = 230f;
    [Header("Sea")]
    public Material seaMaterial;
    public Color seaNear = new Color(0.13f, 0.72f, 0.74f);
    public Color seaFar = new Color(0.10f, 0.50f, 0.74f);
    [Header("Road")]
    public Color roadTint = new Color(0.90f, 0.87f, 0.85f);
    public Material propMaterial;
    [Tooltip("Palette cell of the coloured curb stones. 17 is teal.")]
    public int curbAccent = 17;
    public GameObject lantern;
    public GameObject planter;
    public GameObject banner;
    public GameObject pier;
    public GameObject arch;
    public GameObject finishGate;
    public GameObject finishEffect;
    [Header("Scenery")]
    public List<GameObject> islands = new List<GameObject>();
    public GameObject cloud;
    [Tooltip("Optional, follows the player: petals, fireflies and so on.")]
    public GameObject air;

    public void Apply()
    {
        if (skyMaterial)
        {
            Material sky = new Material(skyMaterial);
            sky.SetColor("_Top", skyTop);
            sky.SetColor("_Mid", skyMiddle);
            sky.SetColor("_Horizon", horizon);
            sky.SetColor("_SunColor", sunColor);
            sky.SetVector("_SunDir", sunDiscDirection.normalized);
            sky.SetFloat("_SunSize", sunSize);
            sky.SetFloat("_Stars", stars);
            RenderSettings.skybox = sky;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = horizon;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ambientSky;
        RenderSettings.ambientEquatorColor = ambientEquator;
        RenderSettings.ambientGroundColor = ambientGround;
        Shader.SetGlobalColor("_ThemeRoadTint", new Color(roadTint.r, roadTint.g, roadTint.b, 1f));

        Light sun = RenderSettings.sun;
        if (!sun)
        {
            foreach (Light item in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (item.type == LightType.Directional) { sun = item; break; }
            }
        }
        if (sun)
        {
            sun.color = sunColor;
            sun.intensity = sunIntensity;
            sun.transform.eulerAngles = sunAngles;
        }

        GameObject sea = GameObject.Find("Sea");
        if (sea && seaMaterial)
        {
            Material water = new Material(seaMaterial);
            water.SetColor("_Near", seaNear);
            water.SetColor("_Far", seaFar);
            foreach (Renderer item in sea.GetComponentsInChildren<Renderer>())
            {
                item.sharedMaterial = water;
            }
        }
    }
}
