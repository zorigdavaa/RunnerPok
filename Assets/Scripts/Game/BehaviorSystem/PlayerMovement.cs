using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using ZPackage;
using UnityEngine.EventSystems;

public class PlayerMovement : MovementForgeRun
{
    Player Player;
    public LayerMask groundLayer; // Layer mask for ground objects
    public float minXLimit = -8f; // Minimum X position limit
    public float maxXLimit = 8f; // Maximum X position limit
    public float rotSpeed = 10f; // Maximum X position limit
    public bool ParentedMove = true;
    Transform childModel;
    public bool ControlAble;
    public ZControlType ControlType = ZControlType.None;
    public BaseMovementState movementState = null;
    Camera cam;
    Plane ControlRaycastPlane;
    public bool addingForwardForece = false;

    public RunningState runningState = new RunningState();
    public SlidingState slideState = new SlidingState();
    public JumpingState jumpingState = new JumpingState();
    public DeadState deadState = new DeadState();
    private void Start()
    {
        Player = Z.Player;
        groundLayer = LayerMask.GetMask("Road");
        childModel = transform.GetChild(0);
        if (playerParent == null)
        {
            playerParent = transform.parent;
        }
        cam = Camera.main;
        ControlRaycastPlane = new Plane(Vector3.up, Vector3.zero);
        ClickAction.performed += Clicked;
        movementState = runningState;
    }

    //Performed is called when click and hold for 0.5 sec
    private void Clicked(InputAction.CallbackContext context)
    {
        // Debug.Log("Click Performed");
    }

    public void SetControlAble(bool value)
    {
        ControlAble = value;
    }
    public void SetControlType(ZControlType value)
    {
        ControlType = value;
        ChildModelRotZero();
        if (value == ZControlType.TwoSide)
        {
            ResetTargetX();
        }
    }
    /// <summary>Drops all speed left from a boost strip, jump pad, jump or slide, and goes back to plain running.</summary>
    public void StopMoving()
    {
        SetMovementState(runningState);
        shouldDoMovement = ShouldDoMovement.None;
        slamDown = false;
        settling = false;
        launchTime = -1;
        if (rb.isKinematic) return;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }
    public void SetMovementState(BaseMovementState state)
    {
        if (movementState != state)
        {
            movementState?.EndState(this);
            movementState = state;
            movementState?.BeginState(this);
        }
    }
    bool steering;
    /// <summary>The latest touch began on a button, so it belongs to the UI until the finger lifts.</summary>
    public bool TouchOnUI { get; private set; }
    static readonly List<RaycastResult> underFinger = new List<RaycastResult>();

    const int NoFinger = -1, MouseFinger = 0; // touch ids start at 1
    int fingerId = NoFinger;
    Vector2 fingerPos;
    readonly HashSet<int> seenFingers = new HashSet<int>(), uiFingers = new HashSet<int>(), downFingers = new HashSet<int>();

    /// <summary>
    /// Runs every frame: a physics step can miss the frame in which a touch begins or ends.
    /// The newest finger that isn't on a button controls the player, so either thumb can steer or swipe.
    /// </summary>
    private void TrackTouch()
    {
        int newest = NoFinger;
        double newestStart = double.MinValue;
        Vector2 newestPos = Vector2.zero;
        downFingers.Clear();

        void Finger(int id, double start, Vector2 pos)
        {
            downFingers.Add(id);
            if (seenFingers.Add(id))
            {
                TouchOnUI = OnButton(pos);
                if (TouchOnUI) uiFingers.Add(id);
            }
            if (uiFingers.Contains(id) || start < newestStart) return;
            newest = id;
            newestStart = start;
            newestPos = pos;
        }

        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                int id = touch.touchId.ReadValue();
                if (touch.isInProgress) Finger(id, touch.startTime.ReadValue(), touch.position.ReadValue());
                else if (id == fingerId) fingerPos = touch.position.ReadValue(); // where it lifted
            }
        }
        if (Pointer.current != null && !(Pointer.current is Touchscreen))
        {
            Vector2 pos = Pointer.current.position.ReadValue();
            if (Pointer.current.press.isPressed) Finger(MouseFinger, 0, pos);
            else if (fingerId == MouseFinger) fingerPos = pos;
        }
        seenFingers.IntersectWith(downFingers);
        uiFingers.IntersectWith(downFingers);

        if (newest != NoFinger && newest != fingerId)
        {
            fingerId = newest;
            fingerPos = newestPos;
            steering = true;
            JustClicked = true;
            SwipeAndPinch.StartTouch(fingerPos); // a swipe is measured within one touch, not from where the last one was
        }
        else if (fingerId != NoFinger)
        {
            if (newest == fingerId) fingerPos = newestPos;
            // Also in the frame the finger lifts: a quick flick is often over by then.
            OnSwipe(SwipeAndPinch.TrackTouch(fingerPos));
            if (newest == NoFinger)
            {
                fingerId = NoFinger;
                steering = false;
            }
        }
    }

    private void OnSwipe(SwipeAndPinch.SwipeDirection swipe)
    {
        if (ControlType != ZControlType.TwoSide) return;
        if (swipe == SwipeAndPinch.SwipeDirection.Up)
        {
            shouldDoMovement = ShouldDoMovement.Jump;
            shouldDoTime = Time.time;
            slamDown = false;
        }
        else if (swipe == SwipeAndPinch.SwipeDirection.Down)
        {
            shouldDoMovement = ShouldDoMovement.Slide;
            shouldDoTime = Time.time;
            slamDown = true;
        }
    }

    /// <summary>Only things that can be clicked count. Health bars and dimmed backgrounds don't.</summary>
    static bool OnButton(Vector2 screenPosition)
    {
        if (!EventSystem.current) return false;
        underFinger.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPosition }, underFinger);
        return underFinger.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(underFinger[0].gameObject);
    }

    private void Update()
    {
        TrackTouch();
        isGrounded = IsGrounded() || OnObstacleTop;
        if (isGrounded) groundedTime = Time.time;
        if (movementState == null)
        {
            SetMovementState(runningState);
        }
        movementState.UpdateState(this);
        // if (Input.GetKeyDown(KeyCode.Q))
        // {
        //     UseParentedMovement(true);
        // }
        // else if (Input.GetKeyDown(KeyCode.E))
        // {
        //     UseParentedMovement(false);
        // }
        // print($"cam jump: {CanJump()} isgrounded: {isGrounded}");
    }

    // void FixedUpdate()
    // {
    //     PlayerControl();
    //     // }
    // }

    public void PlayerControl()
    {
        movementState?.FixedUpdateState(this);
        PushOffObstacle();
        // Move the player forward
        // transform.Translate(Vector3.forward * Speed * Time.deltaTime);

        // if (IsPlaying)
        // {
        if (ControlType == ZControlType.TwoSide)
        {
            // OldController();
            // ViewPortControl();
            ViewPortControl2();
            // RaycastControl();
        }
        else if (ControlType == ZControlType.FourSide)
        {
            if (steering)
            {
                Vector3 TargetLocalPos = Vector3.zero;
                Ray ray = cam.ScreenPointToRay(fingerPos);

                if (ControlRaycastPlane.Raycast(ray, out float enter))
                {
                    //Get the point that is clicked
                    Vector3 hitPoint = ray.GetPoint(enter);

                    //Move your cube GameObject to the point where you clicked
                    TargetLocalPos = transform.parent.InverseTransformPoint(hitPoint + Vector3.forward * 2);
                    TargetLocalPos.x = Mathf.Clamp(TargetLocalPos.x, minXLimit, maxXLimit);
                    TargetLocalPos.z = Mathf.Clamp(TargetLocalPos.z, -1, 10);
                }
                float grip = Time.time < slowedUntil ? slowedTo : 1f;
                transform.localPosition = Vector3.Lerp(transform.localPosition, TargetLocalPos, FightFollow * grip * Time.fixedDeltaTime);
                // befFrameMous = cam.ScreenToViewportPoint(Input.mousePosition);
            }
        }
    }
    const float FightFollow = 8f; // how quickly the player catches up with the finger in a fight
    float slowedUntil, slowedTo = 1f;
    /// <summary>Sticky ground in a fight: 0.3 means the player follows the finger at 30% speed.</summary>
    public void SlowDown(float to, float seconds)
    {
        slowedTo = to;
        slowedUntil = Time.time + seconds;
    }

    float restingTime;
    /// <summary>
    /// Obstacles are not on the Road layer, so standing on top of one gives no forward push and no jump.
    /// After a short rest there, start the player running again so they step off the front.
    /// </summary>
    private void PushOffObstacle()
    {
        Vector3 vel = rb.linearVelocity;
        bool resting = !ParentedMove && !isGrounded && !rb.isKinematic
            && ControlType == ZControlType.TwoSide
            && Mathf.Abs(vel.y) < 0.05f && Mathf.Abs(vel.z) < 0.05f;
        restingTime = resting ? restingTime + Time.fixedDeltaTime : 0;
        if (restingTime > 0.15f)
        {
            vel.z = Speed;
            rb.linearVelocity = vel;
            restingTime = 0;
        }
    }
    public void Forward()
    {
        //Todo Animation Change using Change Animation
        addingForwardForece = false;
        // if (JustJumped)
        // {
        //     // Debug.Log($"Just last jump is {lastJumpFrame} Time frame is {Time.frameCount} ");
        //     return;
        // }

        if (isGrounded && !JustLaunched)
        {
            Vector3 vel = rb.linearVelocity;
            Vector3 flatForward = (transform.forward - Vector3.up * 0.5f).normalized;
            Vector3 groundNormal = GetGroundNormal();
            Vector3 slopeForward = Vector3.ProjectOnPlane(flatForward, groundNormal).normalized;
            Vector3 desiredVelocirt = slopeForward;
            desiredVelocirt = (desiredVelocirt + Vector3.forward).normalized * Speed;
            desiredVelocirt = new Vector3(vel.x, desiredVelocirt.y, desiredVelocirt.z);
            // Debug.DrawLine(transform.position, transform.position + slopeForward * 5, Color.red, 0.1f);
            if (vel.magnitude < Speed)
            {
                // vel = Vector3.Lerp(vel, desiredVelocirt, 0.125f);
                vel = desiredVelocirt;
            }
            else
            {
                vel = Vector3.MoveTowards(vel, desiredVelocirt, 1 * Time.fixedDeltaTime);
            }
            if (!rb.isKinematic)
            {
                rb.linearVelocity = vel;
            }
            addingForwardForece = true;

        }
        // else if (!isGrounded && rb.linearVelocity.y < 0.5f && forceDownGravity)
        else
        {
            // rb.AddForce(Vector3.down * 30, ForceMode.Acceleration);
        }
    }

    public Vector3 GetGroundNormal()
    {
        // Ray ray = new Ray(transform.position + transform.up * 0.2f, -transform.up);
        Ray ray = new Ray(transform.position + transform.up * 0.2f + Vector3.forward * 0.2f, -transform.up);
        if (Physics.Raycast(ray, out RaycastHit hitInfo, 0.6f, LayerMask.GetMask("Road")))
        {
            return hitInfo.normal;
        }
        return Vector3.up;
    }

    Vector3 befFrameMous;
    float targetX;
    const float DragWidth = 40f;        // metres moved by a drag across the whole screen
    const float SteerFollow = 9f;       // how quickly the player catches up with the finger
    const float MaxSteerSpeed = 25f;
    bool settling;                      // the finger lifted, but the player hasn't reached its last position yet
    float steerSpeed, steerFromX;
    bool JustClicked = false;
    const float SlamSpeed = 25f;
    bool slamDown;
    public ShouldDoMovement shouldDoMovement = ShouldDoMovement.None;
    float shouldDoTime = 0;
    // A swipe made a little too early still counts when the player lands. A roll waits longer: it pulls the player down first.
    const float JumpBuffer = 0.3f, SlideBuffer = 0.6f;
    bool shouldDoTimeRecent => Time.time - shouldDoTime < (shouldDoMovement == ShouldDoMovement.Jump ? JumpBuffer : SlideBuffer);
    // Jumping still works this long after running off an edge.
    const float EdgeGrace = 0.12f;
    float groundedTime = -1;
    private void ViewPortControl2()
    {
        Quaternion targetRotation = Quaternion.LookRotation(Vector3.forward, Vector3.up); // Default forward rotation
        if (steering && JustClicked)
        {
            ResetTargetX();
            JustClicked = false;
        }
        if (steering || settling)
        {
            float x = transform.position.x;
            // Pressed against a wall: don't store up distance that would have to be dragged back first.
            if (Mathf.Abs(steerSpeed) > 1 && Mathf.Abs(x - steerFromX) < Mathf.Abs(steerSpeed) * Time.fixedDeltaTime * 0.1f)
            {
                targetX = Mathf.Clamp(targetX, x - 0.5f, x + 0.5f);
            }
            if (steering)
            {
                Vector3 viewPortPos = cam.ScreenToViewportPoint(fingerPos);
                Vector2 moved = viewPortPos - befFrameMous;
                befFrameMous = viewPortPos;
                // A thumb swiping up or down never goes quite straight. Keep the player in line meanwhile.
                bool vertical = Mathf.Abs(moved.y) * Screen.height > 2 * Mathf.Abs(moved.x) * Screen.width;
                targetX += moved.x * DragWidth * (vertical ? 0.25f : 1f);
            }
            // After the finger lifts, finish the move and stop there instead of drifting on.
            settling = true;
            float targetDifX = targetX - x;
            steerFromX = x;
            steerSpeed = Mathf.Abs(targetDifX) > 0.05f ? Mathf.Clamp(targetDifX * SteerFollow, -MaxSteerSpeed, MaxSteerSpeed) : 0;
            if (steerSpeed == 0 && !steering) settling = false;
            if (!rb.isKinematic) rb.linearVelocity = rb.linearVelocity.ChangeX(steerSpeed);

            if (Mathf.Abs(targetDifX) > 0.2f)
            {
                Vector3 moveDirection = new Vector3(Mathf.Sign(targetDifX), 0f, 1f).normalized;
                targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up); // Rotate towards movement direction
            }
        }
        if (slamDown)
        {
            // Swiped down in the air: drop fast, then roll on landing. Any faster and the player goes through the road.
            if (!isGrounded && !rb.isKinematic && rb.linearVelocity.y > -SlamSpeed)
            {
                rb.linearVelocity = rb.linearVelocity.ChangeY(-SlamSpeed);
            }
            slamDown = false;
        }
        LandOnRoad();
        if (shouldDoMovement != ShouldDoMovement.None && shouldDoTimeRecent)
        {
            if (shouldDoMovement == ShouldDoMovement.Jump && CanJump())
            {
                Jump();
            }
            else if (shouldDoMovement == ShouldDoMovement.Slide && CanSlide())
            {
                Slide();
            }
            // shouldDoMovement = ShouldDoMovement.None;
        }
        // Apply the target rotation smoothly in all cases
        childModel.transform.rotation = Quaternion.Lerp(childModel.rotation, targetRotation, Time.deltaTime * rotSpeed);
    }

    /// <summary>A fast drop covers half a metre per physics step. Stop it at the road instead of inside it.</summary>
    private void LandOnRoad()
    {
        float fall = -rb.linearVelocity.y * Time.fixedDeltaTime;
        if (rb.isKinematic || fall < 0.2f) return;
        const float Above = 0.5f;
        if (Physics.Raycast(rb.position + Vector3.up * Above, Vector3.down, out RaycastHit road, Above + fall, groundLayer))
        {
            float gap = Mathf.Max(road.distance - Above, 0);
            rb.linearVelocity = rb.linearVelocity.ChangeY(-gap / Time.fixedDeltaTime);
        }
    }

    private bool CanSlide()
    {
        return Player.GetState() == PlayerState.Obs && isGrounded && movementState != slideState && !JustLaunched;
    }

    private bool CanJump()
    {
        return Player.GetState() == PlayerState.Obs && (isGrounded || JustLeftEdge || StuckOnObstacle) && !JustJumped && !JustLaunched;
    }

    bool JustLeftEdge => movementState != jumpingState && Time.time - groundedTime < EdgeGrace;

    // Barriers and other obstacles are not on the Road layer, so the ground check can't see them.
    // Without these, a player standing on top of one, or pinned against its side in mid-air, can't jump away.
    float obstacleFloorTime = -1;
    float obstacleWallTime = -1;
    const float ContactMemory = 0.1f;
    bool OnObstacleTop => Time.time - obstacleFloorTime < ContactMemory;
    /// <summary>Touching an obstacle's front face, so pushing forward would only press into it.</summary>
    public bool BlockedAhead => Time.time - obstacleWallTime < ContactMemory;
    bool StuckOnObstacle => BlockedAhead && Mathf.Abs(rb.linearVelocity.y) < 1f;

    void OnCollisionStay(Collision collision)
    {
        if (((1 << collision.gameObject.layer) & groundLayer) != 0)
        {
            return;
        }
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            if (normal.y > 0.5f)
            {
                obstacleFloorTime = Time.time;
            }
            else if (normal.y > -0.5f && normal.z < -0.5f)
            {
                // the obstacle's front face, blocking the run
                obstacleWallTime = Time.time;
            }
        }
    }

    public void ResetTargetX()
    {
        befFrameMous = cam.ScreenToViewportPoint(fingerPos);
        targetX = transform.position.x;
        settling = false;
        steerSpeed = 0;
        JustClicked = true;
    }

    public override void UseParentedMovement(bool val)
    {
        if (ParentedMove != val)
        {
            if (val)
            {
                Vector3 tileStart = Z.LS.LastInstLvl.PlayerBeingTile.start.position;
                Vector3 toBeParentPos = new Vector3(tileStart.x, tileStart.y, transform.position.z);
                // Vector3 toBeParentPos = transform.position;
                playerParent.transform.position = toBeParentPos;
                transform.SetParent(playerParent);
                Vector3 tobeLocaPos = transform.localPosition;
                tobeLocaPos.z = 0;
                transform.localPosition = tobeLocaPos;
            }
            else
            {
                transform.SetParent(null);
            }
            ParentedMove = val;
        }
        // print(rb.velocity);

    }

    internal void ChildModelRotZero()
    {
        childModel.transform.rotation = Quaternion.identity;
    }
    // int jumpFrameSkipper = 2;
    public int lastJumpFrame = 0;


    public void Jump()
    {

        SetMovementState(jumpingState);
        shouldDoMovement = ShouldDoMovement.None;
    }
    float launchTime = -1;
    /// <summary>Just thrown by a jump pad: running, jumping and sliding must not replace that speed.</summary>
    public bool JustLaunched => Time.time - launchTime < 0.2f;
    /// <param name="landingX">Where a finger already held down should steer to; dragging still moves it.</param>
    public void Launch(Vector3 velocity, float landingX)
    {
        targetX = landingX;
        settling = false;
        launchTime = Time.time;
        shouldDoMovement = ShouldDoMovement.None;
        SetMovementState(runningState);
        rb.linearVelocity = velocity;
    }
    public bool JustJumped => lastJumpFrame + 4 >= Time.frameCount;
    [SerializeField] AnimationCurve jumpCurve;



    // public void StopSlide()
    // {
    //     if (slideCoroutine != null)
    //     {
    //         StopCoroutine(slideCoroutine);
    //         // animController.Slide(false);
    //         // animController.SetRoll(false);
    //         animController.ChangeAnimation("Run");
    //         CapsuleCollider coliider = GetComponent<CapsuleCollider>();
    //         Vector3 center = coliider.center;
    //         coliider.height = 2f;
    //         center.y = 1f;
    //         coliider.center = center;
    //         slideCoroutine = null;
    //     }

    // }

    public AnimationCurve slideCurve;
    // Coroutine slideCoroutine = null;
    public void Slide()
    {
        SetMovementState(slideState);
        shouldDoMovement = ShouldDoMovement.None;
        // slideCoroutine = StartCoroutine(LocalCor());
        // IEnumerator LocalCor()
        // {
        //     float t = 0;
        //     float time = 0;
        //     float duration = 0.8f;
        //     // animController.Slide(true);
        //     CapsuleCollider coliider = GetComponent<CapsuleCollider>();
        //     Vector3 center = coliider.center;
        //     bool colliderAdjusted = false;
        //     while (time < duration)
        //     {
        //         time += Time.deltaTime;
        //         t = time / duration;
        //         if (!colliderAdjusted && t >= 0.1f)
        //         {
        //             coliider.height = 1f;

        //             center.y = 0.5f;
        //             coliider.center = center;
        //             colliderAdjusted = true;
        //         }

        //         // Step 1: Get the character's forward direction
        //         Vector3 flatForward = (Vector3.forward - Vector3.up * 0.2f).normalized;
        //         // Step 2: Project it onto the slope
        //         Vector3 groundNormal = GetGroundNormal();
        //         Vector3 slopeForward = Vector3.ProjectOnPlane(flatForward, groundNormal).normalized;
        //         // Step 3: Use that as your desired direction
        //         Vector3 desiredVelocity = slopeForward * Speed * slideCurve.Evaluate(t);
        //         rb.linearVelocity = desiredVelocity;
        //         yield return null;
        //     }
        //     // animController.ChangeAnimation("Run");
        //     // animController.Slide(false);
        //     // animController.SetRoll(false);
        //     coliider.height = 2f;
        //     center.y = 1f;
        //     coliider.center = center;
        //     slideCoroutine = null;
        //     SetMovementState(runningState);
        // }
    }

    public bool IsGrounded()
    {
        return Physics.CheckSphere(transform.position, 0.15f, LayerMask.GetMask("Road"));
    }
    // [SerializeField] bool forceDownGravity = false;

    // internal void SetGravity(bool v)
    // {
    //     forceDownGravity = v;
    // }
}
public enum ShouldDoMovement
{
    None,
    Jump,
    Slide
}