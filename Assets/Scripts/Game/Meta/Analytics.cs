using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using ZKitSDK;
#if ZKIT
using GameAnalyticsSDK;
#endif

/// <summary>
/// GameAnalytics design events for game moments (skills, purchases, upgrades, ...). The one place game code sends
/// them: <c>Analytics.Design("skill", "picked", name)</c>. Each event is prefixed with the level ("L003"), so the
/// dashboard can split by level. Sent only with the ZKIT define and once ZKit is initialized (Preload scene); pressing
/// Play in Main just logs them when <see cref="logInEditor"/> is on. Level start / complete / fail are progression
/// events, sent by ProgressionEventHandler through TinySauce.
/// GA rules: up to 5 parts split by ':', each 1-64 of [A-Za-z0-9 -_.()!?]; <see cref="Part"/> cleans a name to fit.
/// </summary>
public static class Analytics
{
    public static bool logInEditor = true;

    /// <summary>"L003:{parts...}" as a design event. Empty parts are left out; at most 4 parts after the level.</summary>
    public static void Design(params string[] parts) => Send(Build(parts), null);

    /// <summary>Same with a value (a price, a level, a count).</summary>
    public static void DesignValue(float value, params string[] parts) => Send(Build(parts), value);

    static string Build(string[] parts)
    {
        var sb = new StringBuilder("L" + Mathf.Max(1, PlayerPrefs.GetInt("level", 1)).ToString("000"));
        int n = 1;
        foreach (var p in parts)
        {
            if (n >= 5) break;
            var clean = Part(p);
            if (clean.Length == 0) continue;
            sb.Append(':').Append(clean);
            n++;
        }
        return sb.ToString();
    }

    static readonly Regex Bad = new(@"[^A-Za-z0-9 \-_\.\(\)!\?]");
    static readonly Regex Copy = new(@"\s*\((Clone|\d+)\)|\s+\d+$");

    /// <summary>A GA-safe event part from any name: drops "(Clone)" / " (1)", odd characters, cuts to 64.</summary>
    public static string Part(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = Copy.Replace(s, "");
        s = Bad.Replace(s, "").Trim();
        if (s.Length > 64) s = s.Substring(0, 64);
        return s;
    }

    static void Send(string id, float? value)
    {
#if UNITY_EDITOR
        if (logInEditor) Debug.Log(value.HasValue ? $"[GA] design {id} = {value.Value}" : $"[GA] design {id}");
#endif
#if ZKIT
        if (!ZKit.IsInitialized()) return;
        if (value.HasValue) GameAnalytics.NewDesignEvent(id, value.Value);
        else GameAnalytics.NewDesignEvent(id);
#endif
    }
}
