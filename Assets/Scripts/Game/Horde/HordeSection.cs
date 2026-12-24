using UnityEngine;
using ZPackage;

/// <summary>The road the horde fight happens on. It never ends by itself.</summary>
public class HordeSection : FightSection
{
    const float RunUpSeconds = 1.1f; // a normal fight waits for the player to reach its tile, which is a long jog from the menu

    public override void StartSection(Level level)
    {
        Reset();
        Init(level);
        level.player.ChangeState(PlayerState.Obs);
        level.SpawnTile(level.BaseTilePf);
        FunctionTimer.WaitAndCall(level, RunUpSeconds, InsEnemsBeforePlayer);
    }

    public override void InsEnemsBeforePlayer()
    {
        curLevel.player.ChangeState(PlayerState.Fight);
        HordeMode.Enter(curLevel);
    }
}
