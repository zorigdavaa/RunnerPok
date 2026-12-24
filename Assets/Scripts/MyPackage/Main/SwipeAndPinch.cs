using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public static class SwipeAndPinch
{
    // private static InputAction clickAction;
    // public static InputAction ClickAction
    // {
    //     get {
    //         if (clickAction == null)
    //         {
    //             clickAction = InputSystem.actions.FindAction("Click");
    //         }
    //         return clickAction; }
    // }

    private static Vector2 startPos;
    private static float startTime;
    private static bool isTouching = false;

    private static float lastPinchDistance = 0f;

    public enum SwipeDirection
    {
        None,
        Up,
        Down,
        Left,
        Right
    }


    // --- Up / down swipes while the finger may still be down (jump and roll) ---
    const float SwipeInches = 0.2f;     // about 5 mm of finger travel, the same on every phone
    const float SwipeWindow = 0.25f;    // the travel has to happen within this many seconds
    const float RestTime = 0.1f;        // a finger this long at rest can swipe the same way again

    struct Sample { public float time; public Vector2 pos; }
    static readonly List<Sample> samples = new List<Sample>();
    static SwipeDirection lastFired;
    static SwipeDirection firedNow;
    static int firedFrame = -1;

    /// <summary>Swipe length in pixels. Some phones report a wrong dpi, so it stays within 4-8% of the screen height.</summary>
    static float GetThreshold()
    {
        return Mathf.Clamp(Screen.dpi * SwipeInches, Screen.height * 0.04f, Screen.height * 0.08f);
    }

    /// <summary>Forgets the last touch, so its position can't make a new tap look like a swipe.</summary>
    internal static void StartTouch(Vector2 pos)
    {
        samples.Clear();
        lastFired = SwipeDirection.None;
        AddSample(pos, Time.unscaledTime);
    }

    /// <summary>
    /// Call every frame of a touch, also the one in which the finger lifts. Reports a swipe as soon as it is long enough,
    /// once per swipe. Afterwards <see cref="UpDrag"/> and <see cref="DownDrag"/> answer for this frame.
    /// </summary>
    internal static SwipeDirection TrackTouch(Vector2 pos)
    {
        SwipeDirection swipe = Detect(pos, Time.unscaledTime);
        if (swipe != SwipeDirection.None)
        {
            firedNow = swipe;
            firedFrame = Time.frameCount;
        }
        return swipe;
    }

    static void AddSample(Vector2 pos, float now)
    {
        samples.RemoveAll(x => now - x.time > SwipeWindow);
        samples.Add(new Sample { time = now, pos = pos });
    }

    static SwipeDirection Detect(Vector2 pos, float now)
    {
        AddSample(pos, now);
        float threshold = GetThreshold();

        Vector2 up = Vector2.zero, down = Vector2.zero;
        bool rested = false;
        float recentTravel = 0;
        foreach (Sample sample in samples)
        {
            Vector2 travel = pos - sample.pos;
            if (travel.y > up.y) up = travel;
            if (travel.y < down.y) down = travel;
            if (now - sample.time >= RestTime) rested = true;
            else recentTravel = Mathf.Max(recentTravel, Mathf.Abs(travel.y));
        }
        // One long swipe is one jump. The same direction counts again after a short rest, the opposite one right away.
        if (rested && recentTravel < threshold * 0.25f) lastFired = SwipeDirection.None;

        SwipeDirection swipe = SwipeDirection.None;
        if (IsSwipe(up, threshold) && lastFired != SwipeDirection.Up) swipe = SwipeDirection.Up;
        else if (IsSwipe(down, threshold) && lastFired != SwipeDirection.Down) swipe = SwipeDirection.Down;

        if (swipe != SwipeDirection.None)
        {
            lastFired = swipe;
            samples.Clear();
            AddSample(pos, now);
        }
        return swipe;
    }

    /// <summary>Mostly vertical, so steering sideways with a sloping finger doesn't jump.</summary>
    static bool IsSwipe(Vector2 travel, float threshold) =>
        Mathf.Abs(travel.y) >= threshold && Mathf.Abs(travel.y) > Mathf.Abs(travel.x);

    public static bool UpDrag() => firedFrame == Time.frameCount && firedNow == SwipeDirection.Up;
    public static bool DownDrag() => firedFrame == Time.frameCount && firedNow == SwipeDirection.Down;

    public static SwipeDirection GetSwipe()
    {
        SwipeDirection direction = SwipeDirection.None;

#if UNITY_EDITOR || UNITY_STANDALONE
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            startPos = Mouse.current.position.ReadValue();
            startTime = Time.time;
            isTouching = true;
            Debug.Log("Mouse Pressed at: " + startPos);
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame && isTouching)
        {
            Vector2 endPos = Mouse.current.position.ReadValue();
            float duration = Time.time - startTime;
            isTouching = false;
            direction = DetectSwipe(startPos, endPos, duration);
            Debug.Log($"Mouse Released at: {endPos} | Duration: {duration} | Direction: {direction}");
        }
#endif

#if UNITY_ANDROID || UNITY_IOS
        EnhancedTouchSupport.Enable();

        if (Touch.activeTouches.Count == 1)
        {
            var finger = Touch.activeTouches[0];

            if (finger.phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                startPos = finger.screenPosition;
                startTime = Time.time;
            }

            if (finger.phase == UnityEngine.InputSystem.TouchPhase.Ended)
            {
                Vector2 endPos = finger.screenPosition;
                float duration = Time.time - startTime;
                direction = DetectSwipe(startPos, endPos, duration);
            }
        }
#endif

        return direction;
    }

    private static SwipeDirection DetectSwipe(Vector2 start, Vector2 end, float duration)
    {
        float maxSwipeTime = 0.5f;
        float swipeThreshold = 100f;

        if (duration > maxSwipeTime)
        {
            Debug.Log($"Duration too long {duration}");
            return SwipeDirection.None;
        }

        Vector2 delta = end - start;
        if (delta.magnitude < swipeThreshold)
        {
            Debug.Log($"delta not Reached {delta}");
            return SwipeDirection.None;
        }

        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
        {
            return delta.x > 0 ? SwipeDirection.Right : SwipeDirection.Left;
        }
        else
        {
            return delta.y > 0 ? SwipeDirection.Up : SwipeDirection.Down;
        }
    }

    public static float GetPinchDelta()
    {
        float pinchDelta = 0f;

#if UNITY_EDITOR || UNITY_STANDALONE
        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                pinchDelta = scroll;
            }
        }
#endif

#if UNITY_ANDROID || UNITY_IOS
        EnhancedTouchSupport.Enable();

        if (Touch.activeTouches.Count == 2)
        {
            var t1 = Touch.activeTouches[0];
            var t2 = Touch.activeTouches[1];

            float currentDistance = Vector2.Distance(t1.screenPosition, t2.screenPosition);

            if (lastPinchDistance > 0f)
            {
                pinchDelta = currentDistance - lastPinchDistance;
            }

            lastPinchDistance = currentDistance;
        }
        else
        {
            lastPinchDistance = 0f;
        }
#endif

        return pinchDelta;
    }

}
