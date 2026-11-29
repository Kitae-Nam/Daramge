using UnityEngine;

namespace CHG._02_Scripts.Player.Respawn
{
    public interface IRespawnable
    {
        void EnterArea(RespawnArea area);
        void ExitArea(RespawnArea area);
        void RespawnFromFall();
        void RespawnAt(Vector3 position);
    }
}