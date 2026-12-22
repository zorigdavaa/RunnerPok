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

    /// <summary>Runs every frame: a physics step can miss the frame in which a touch begins or ends.</summary>
    private void TrackTouch()
    {
        if (IsDown || (IsClick && !steering && !TouchOnUI))
        {
            TouchOnUI = OnButton(Pointer.current.position.ReadValue());
            steering = !TouchOnUI;
            JustClicked = true;
            SwipeAndPinch.StartTouch(); // a swipe is measured within one touch, not from where the last one was
        }
        if (!IsClick) steering = false;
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
                Ray ray = cam.ScreenPointToRay(Pointer.current.position.ReadValue());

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
                transform.localPosition = Vector3.Lerp(transform.localPosition, TargetLocalPos, 5 * grip * Time.fixedDeltaTime);
                // befFrameMous = cam.ScreenToViewportPoint(Input.mousePosition);
            }
        }
    }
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
    bool JustClicked = false;
    const float MaxSlamSpeed = 25f;
    public ShouldDoMovement shouldDoMovement = ShouldDoMovement.None;
    float shouldDoTime = 0;
    bool shouldDoTimeRecent => Time.time - shouldDoTime < 0.2f;
    private void ViewPortControl2()
    {
        SwipeAndPinch.TrackPos();
        Quaternion targetRotation = Quaternion.LookRotation(Vector3.forward, Vector3.up); // Default forward rotation
        if (steering)
        {
            if (JustClicked)
            {
                ResetTargetX();
                JustClicked = false;
            }
            // Vector3 vel = rb.linearVelocity;
            // vel.x = 0;
            // rb.linearVelocity = vel;
            rb.linearVelocity = rb.linearVelocity.ChangeX(0);
            // Convert mouse position to viewport position
            Vector3 viewPortPos = cam.ScreenToViewportPoint(Pointer.current.position.ReadValue());
            float xDif = (viewPortPos.x - befFrameMous.x) * 40;
            targetX += xDif;
            Vector3 targetPos = new Vector3(targetX, transform.position.y, transform.position.z);
            // targetPos.x = Mathf.Clamp(targetPos.x, minXLimit, maxXLimit);
            befFrameMous = viewPortPos;
            float targetDifX = targetPos.x - transform.position.x;

            if (Mathf.Abs(targetDifX) > 0.2f)
            {
                // transform.position = Vector3.Lerp(transform.position, targetPos, 0.125f);
                // Vector3 lerped = Vector3.Lerp(transform.position, targetPos, 0.125f);
                // rb.MovePosition(lerped);
                float sideSpeed = targetDifX * 4;
                // sideSpeed = Helpers.FixValue(sideSpeed);
                // sideSpeed = Mathf.Clamp(sideSpeed, 1, 15);
                rb.linearVelocity = rb.linearVelocity.ChangeX(sideSpeed);
                // print(rb.linearVelocity.x + " and targetX " + (targetPos.x - transform.position.x));

                float directionSign = Mathf.Sign(targetDifX);
                Vector3 moveDirection = new Vector3(directionSign, 0f, 1f).normalized;
                targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up); // Rotate towards movement direction
            }
            // else
            // {
            //     // Slow down horizontal movement when close to target
            // transform.position = Vector3.Lerp(transform.position, targetPos, 0.125f);
            // }
        }
        // if (IsUp && GetUIObjectUnderPointer() == null)
        if (steering && SwipeAndPinch.UpDrag())
        {
            // Jump();
            shouldDoMovement = ShouldDoMovement.Jump;
            shouldDoTime = Time.time;
        }
        if (steering && SwipeAndPinch.DownDrag())
        {
            // The drag lasts many physics steps. Without a limit the push adds up until the player goes through the road.
            if (!isGrounded && rb.linearVelocity.y > -MaxSlamSpeed)
            {
                // animController.SetRoll(true);
                rb.AddForce(Vector3.down * 500);
            }
            shouldDoMovement = ShouldDoMovement.Slide;
            shouldDoTime = Time.time;
        }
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

    private bool CanSlide()
    {
        return Player.GetState() == PlayerState.Obs && isGrounded && movementState != slideState && !JustLaunched;
    }

    private bool CanJump()
    {
        return Player.GetState() == PlayerState.Obs && (isGrounded || StuckOnObstacle) && !JustJumped && !JustLaunched;
    }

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
        // befFrameMous = cam.ScreenToViewportPoint(Input.mousePosition);
        befFrameMous = cam.ScreenToViewportPoint(Pointer.current.position.ReadValue());
        targetX = transform.localPosition.x;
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