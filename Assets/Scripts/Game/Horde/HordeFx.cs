using System.Collections.Generic;
using UnityEngine;

/// <summary>Effects of the horde mode. Finished ones are played again, because hundreds are needed in a minute.</summary>
public class HordeFx : MonoBehaviour
{
    const float Life = 2f;
    const int MostOfOneKind = 24;

    class Used { public GameObject Prefab; public ParticleSystem Effect; public float Until; }

    static HordeFx current;
    readonly Dictionary<GameObject, Stack<ParticleSystem>> free = new Dictionary<GameObject, Stack<ParticleSystem>>();
    readonly Dictionary<GameObject, int> made = new Dictionary<GameObject, int>();
    readonly List<Used> used = new List<Used>();

    void Awake() => current = this;

    /// <summary>Plays the effect at a place in the arena. Skipped when too many of its kind are showing already.</summary>
    public static void Play(GameObject prefab, Vector3 local, float scale = 1f)
    {
        if (current && prefab) current.Show(prefab, local, scale);
    }

    void Show(GameObject prefab, Vector3 local, float scale)
    {
        if (!free.TryGetValue(prefab, out var stack)) free[prefab] = stack = new Stack<ParticleSystem>();
        ParticleSystem effect;
        if (stack.Count > 0) effect = stack.Pop();
        else
        {
            made.TryGetValue(prefab, out int count);
            if (count >= MostOfOneKind) return;
            made[prefab] = count + 1;
            GameObject copy = Instantiate(prefab, Arena.Root);
            // some effect prefabs remove themselves when done; these are kept
            foreach (var system in copy.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = system.main;
                main.stopAction = ParticleSystemStopAction.None;
            }
            effect = copy.GetComponentInChildren<ParticleSystem>(true);
            if (!effect) { Destroy(copy, Life); return; }
        }
        Transform root = effect.transform;
        while (root.parent != Arena.Root && root.parent) root = root.parent;
        root.gameObject.SetActive(true);
        root.localPosition = local;
        root.localScale = prefab.transform.localScale * scale;
        foreach (var system in root.GetComponentsInChildren<ParticleSystem>()) { system.Clear(false); system.Play(false); }
        used.Add(new Used { Prefab = prefab, Effect = effect, Until = Time.time + Life });
    }

    void Update()
    {
        for (int i = used.Count - 1; i >= 0; i--)
        {
            if (Time.time < used[i].Until) continue;
            ParticleSystem effect = used[i].Effect;
            if (effect)
            {
                Transform root = effect.transform;
                while (root.parent != Arena.Root && root.parent) root = root.parent;
                root.gameObject.SetActive(false);
                free[used[i].Prefab].Push(effect);
            }
            used.RemoveAt(i);
        }
    }
}
