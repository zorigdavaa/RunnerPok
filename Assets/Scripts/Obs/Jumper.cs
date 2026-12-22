using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using ZPackage.Helper;

public class Jumper : MonoBehaviour, ICollisionAction
{
    [SerializeField] Vector3 JumperForce;
    // public Tile CurrentTile;
    public Transform nextJumper;
    public Transform NextJumper
    {
        get { return nextJumper; }
        set
        {
            nextJumper = value;
            NextJumpTarget = value.position;
        }
    }

    public Vector3 NextJumpTarget;
    [SerializeField] Animation anim;
    public Transform pointer;
    public bool Test;
    [SerializeField] float jumpAng;
    public void Start()
    {
        if (NextJumper)
        {
            // JumperForce = PhysicsHelper.CalcBallisticVelocityVector(transform.position, NextJumper.transform.position, 60f);
            NextJumpTarget = NextJumper.position; ;
            // JumperForce = PhysicsHelper.CalcBallisticVelocityVector(transform.position, NextJumpTarget, 45f);
        }
        // else
        // {
        //     if (CurrentTile)
        //     {

        //         CurrentTile.OnNextTileSet += OnNextTileSet;
        //     }
        // }
        Direction();
    }

    private void Direction()
    {
        // JumperForce is only worked out at launch, so point the arrow at the real target.
        // Some pads are turned round on purpose and throw the player back.
        float forward = nextJumper ? NextJumpTarget.z - transform.position.z : JumperForce.z;
        if (forward > 0)
        {
            pointer.LookAt(pointer.position + Vector3.forward);
        }
        else
        {
            pointer.LookAt(pointer.position - Vector3.forward);
        }
    }

    // private void OnNextTileSet(object sender, EventArgs e)
    // {
    //     if (!NextJumper)
    //     {
    //         Tile nextTile = (Tile)sender;
    //         // JumperForce = PhysicsHelper.CalcBallisticVelocityVector(transform.position, nextTile.start.position, 60f);
    //         NextJumpTarget = nextTile.start.position + Vector3.forward * 1f;
    //         // JumperForce = PhysicsHelper.CalcBallisticVelocityVector(transform.position, NextJumpTarget, 60f);
    //         // JumperForce = PhysicsHelper.CalcBallisticVelocityVector(transform.position, NextJumpTarget, 45f);
    //         CalcForce(transform.position);
    //         Direction();
    //     }
    // }
    // public void OnTriggerEnter(Collider other)
    // {
    //     if (Test && other.GetComponent<Rigidbody>())
    //     {
    //         other.GetComponent<Rigidbody>().velocity = JumperForce;
    //     }
    // }

    public void CollisionAction(Character character)
    {

        if (character is Player player)
        {
            // player.Movement.UseParentedMovement(false);
            // player.Movement.StopSlide();
            anim.Play();
            CalcForce(character.transform.position);
            // player.Movement.SetGravity(false);
            character.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            character.GetComponent<Rigidbody>().linearVelocity = JumperForce;
        }

        // print(character.GetComponent<Rigidbody>().velocity);
        // Debug.Break();
        // character.GetComponent<Rigidbody>().AddForce(Vector3.up * 400);
    }

    private void CalcForce(Vector3 From)
    {
        // if (!NextJumper.gameObject.GetComponent<Jumper>())
        // {
        //     NextJumpTarget += Vector3.forward * 2;
        // }
        // The pad may have been moved since Start, so read the target again.
        if (nextJumper)
        {
            NextJumpTarget = nextJumper.position;
        }
        NextJumpTarget.x = transform.position.x;
        // float ydiff = NextJumper.position.y - transform.position.y;
        // jumpAng = Mathf.Lerp(40, 60, Mathf.InverseLerp(0, 20, ydiff));
        jumpAng = PhysicsHelper.CalculateLaunchAngle(From, NextJumpTarget);
        jumpAng = Mathf.Clamp(jumpAng, 30, 75);
        if (jumpAng > 31)
        {
            jumpAng += 10;
        }
        Vector3 toTarget = NextJumpTarget - From;
        float flatDistance = new Vector2(toTarget.x, toTarget.z).magnitude;
        // Too steep for this angle: the ballistic formula has no solution and would throw,
        // leaving the player to drop. Arc over the target instead.
        if (flatDistance * Mathf.Tan(jumpAng * Mathf.Deg2Rad) <= toTarget.y + 0.5f)
        {
            JumperForce = ArcOver(toTarget, 3f);
            return;
        }
        JumperForce = PhysicsHelper.CalcBallisticVelocityVectorNew(From, NextJumpTarget, jumpAng);
        // JumperForce = PhysicsHelper.CalcBallisticVelocityVector(From, NextJumpTarget, jumpAng);
    }

    private static Vector3 ArcOver(Vector3 toTarget, float clearance)
    {
        float g = Physics.gravity.magnitude;
        float apex = Mathf.Max(toTarget.y, 0) + clearance;
        float time = Mathf.Sqrt(2 * apex / g) + Mathf.Sqrt(2 * (apex - toTarget.y) / g);
        return new Vector3(toTarget.x / time, Mathf.Sqrt(2 * g * apex), toTarget.z / time);
    }
}
