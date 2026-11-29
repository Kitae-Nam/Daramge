using CHG._02_Scripts.Player;
using CHG._02_Scripts.Player.Respawn;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class TrafficCarPlayerCollision : MonoBehaviour
{
    [SerializeField] private Transform respawnPoint;

    private int playerLayer;

    private void Awake()
    {
        playerLayer = LayerMask.NameToLayer("Player");
        GetComponent<BoxCollider>().isTrigger = true;
        Debug.Assert(respawnPoint != null, $"respawn point is null : {gameObject.name}");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer != playerLayer)
            return;

        PlayerController player = other.GetComponentInParent<PlayerController>();

        if (player != null)
            HandlePlayerHit(player);
    }

    private void HandlePlayerHit(PlayerController player)
    {
        IRespawnable respawnable = player.GetModule<IRespawnable>();
        respawnable?.RespawnAt(respawnPoint.position);
    }
}
