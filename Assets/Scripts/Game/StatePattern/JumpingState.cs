using UnityEngine;

public class JumpingState : BaseMovementState
{
    public override void BeginState(PlayerMovement manager)
    {
        manager.transform.position += Vector3.up * 0.25f;
        manager.lastJumpFrame = Time.frameCount;
        // StopSlide();
        Vector3 vel = manager.rb.linearVelocity;
        vel.y = 10;
        if (manager.BlockedAhead)
        {
            // still pressing into the obstacle would let friction eat the jump
            vel.z = Mathf.Min(vel.z, 0);
        }
        manager.rb.linearVelocity = vel;
        // animController.ChangeAnimation("Jump");
        // manager.SetGravity(true);
    }

    public override void EndState(PlayerMovement manager)
    {
        // throw new System.NotImplementedException();
    }

    public override void FixedUpdateState(PlayerMovement manager)
    {
        // A jump from against an obstacle starts with no forward speed and would land back in front of it.
        // Rise past its face first (pushing into it lets friction hold the player there), then carry on forward.
        if (manager.ParentedMove || manager.rb.isKinematic || manager.JustLaunched || manager.BlockedAhead)
        {
            return;
        }
        Vector3 vel = manager.rb.linearVelocity;
        if (vel.z < manager.Speed)
        {
            vel.z = manager.Speed;
            manager.rb.linearVelocity = vel;
        }
    }

    public override void UpdateState(PlayerMovement manager)
    {
        if (manager.rb.linearVelocity.y > 0.5f)
        {
            manager.animController.ChangeAnimation("Jump");
        }
        else
        {
            manager.animController.ChangeAnimation("Fall");
        }

        if (!manager.isGrounded && manager.rb.linearVelocity.y < 0.1f)
        {
            // manager.rb.AddForce(Vector3.down * 10);
        }
        if (!manager.JustJumped && manager.isGrounded)
        {
            manager.SetMovementState(null);
        }
    }
}
