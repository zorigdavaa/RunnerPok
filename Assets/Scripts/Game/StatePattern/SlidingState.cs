using UnityEngine;

public class SlidingState : BaseMovementState
{
    CapsuleCollider coliider;
    Vector3 center;
    float duration = 0.8f;
    float time = 0;
    float t = 0;
    public override void BeginState(PlayerMovement manager)
    {
        // manager.animController.ChangeAnimation("LandRoll");
        coliider = manager.GetComponent<CapsuleCollider>();
        // Low from the first moment, so a late roll still fits under the obstacle.
        center = coliider.center;
        coliider.height = 1f;
        center.y = 0.5f;
        coliider.center = center;
        time = 0;
        t = 0;
    }

    public override void EndState(PlayerMovement manager)
    {
        // animController.ChangeAnimation("Run");
        coliider.height = 2f;
        center.y = 1f;
        coliider.center = center;
        // slideCoroutine = null;
    }

    public override void FixedUpdateState(PlayerMovement manager)
    {
        // throw new System.NotImplementedException();
    }

    public override void UpdateState(PlayerMovement manager)
    {
        time += Time.deltaTime;
        t = time / duration;
        if (manager.isGrounded)
        {
            // Step 1: Get the character's forward direction
            Vector3 flatForward = (Vector3.forward - Vector3.up * 0.2f).normalized;
            // Step 2: Project it onto the slope
            Vector3 groundNormal = manager.GetGroundNormal();
            Vector3 slopeForward = Vector3.ProjectOnPlane(flatForward, groundNormal).normalized;
            // Step 3: Use that as your desired direction
            Vector3 desiredVelocity = slopeForward * manager.Speed * manager.slideCurve.Evaluate(t);
            manager.rb.linearVelocity = desiredVelocity;
        }
        else
        {
            manager.rb.AddForce(Vector3.down * 10);
            // if (true)
            // {

            //     manager.rb.linearVelocity = desiredVelocity;
            // }
        }

        manager.animController.ChangeAnimation("LandRoll");
        if (t >= 1)
        {
            manager.SetMovementState(null);
        }
    }
}
