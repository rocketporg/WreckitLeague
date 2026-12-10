using Microsoft.Xna.Framework;

namespace WreckitLeague.Core.Respawning;

internal class RespawnComponent
{
    public Vector2? PendingRespawnPosition = null;
    public int RespawnDelayInSeconds = 3;
    public Vector2? RespawnPosition = null;
    public float RemainingRespawnTime = 0f;
}
