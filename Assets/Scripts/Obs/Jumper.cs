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
            player.Movement.Launch(JumperForce, NextJumpTarget.x);
        }

        // print(character.GetComponent<Rigidbody>().velocity);
        // Debug.Break();
        // character.GetComponent<Rigidbody>().AddForce(Vector3.up * 400);
    }

    private void CalcForce(Vector3 From)
    {
        // The pad may have been moved since Start, so read the target again.
        if (nextJumper)
        {
            NextJumpTarget = nextJumper.position;
        }
        NextJumpTarget.x = transform.position.x;
        AimAtNextTile();
        JumperForce = ArcOver(NextJumpTarget - From);
    }

    /// <summary>
    /// The last pad of a jump section throws the player onto the tile that really follows:
    /// its first pad when that is another jump section, otherwise solid road well past the edge.
    /// </summary>
    private void AimAtNextTile()
    {
        Tile tile = GetComponentInParent<Tile>();
        if (!tile || !tile.Nexttile || NextJumpTarget.z < tile.end.position.z - 1) return;

        Tile next = tile.Nexttile;
        Vector3 start = next.start.position;
        foreach (Jumper pad in next.GetComponentsInChildren<Jumper>())
        {
            if (Mathf.Abs(pad.transform.position.z - start.z) < 3)
            {
                // A little into the pad: coming down short of it hits the front edge of the road.
                NextJumpTarget = pad.transform.position + Vector3.forward;
                return;
            }
        }
        // Stay in this pad's lane where there is road, else take the nearest lane that has some.
        const float past = 6;
        float lane = Mathf.Clamp(transform.position.x, start.x - 6, start.x + 6);
        float best = start.x;
        for (float x = start.x - 6; x <= start.x + 6; x++)
        {
            if (Mathf.Abs(x - lane) < Mathf.Abs(best - lane) && HasRoad(new Vector3(x, start.y, start.z + past)))
            {
                best = x;
            }
        }
        if (HasRoad(new Vector3(lane, start.y, start.z + past))) best = lane;
        NextJumpTarget = new Vector3(best, start.y, start.z + past);
    }

    private static bool HasRoad(Vector3 point)
    {
        return Physics.Raycast(point + Vector3.up * 2, Vector3.down, 4, LayerMask.GetMask("Road"));
    }

    // Always come down onto the target. A flat, fast throw can sail straight past a high pad.
    private static Vector3 ArcOver(Vector3 toTarget)
    {
        float g = Physics.gravity.magnitude;
        float clearance = Mathf.Max(3, Mathf.Abs(toTarget.z) * 0.16f);
        float apex = Mathf.Max(toTarget.y, 0) + clearance;
        float time = Mathf.Sqrt(2 * apex / g) + Mathf.Sqrt(2 * (apex - toTarget.y) / g);
        return new Vector3(toTarget.x / time, Mathf.Sqrt(2 * g * apex), toTarget.z / time);
    }
}
