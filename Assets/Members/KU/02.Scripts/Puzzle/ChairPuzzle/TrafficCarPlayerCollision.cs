using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class TrafficCarPlayerCollision : MonoBehaviour
{
    private int playerLayer;

    private void Awake()
    {
        playerLayer = LayerMask.NameToLayer("Player");
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer != playerLayer)
            return;

        Transform player = other.attachedRigidbody != null
            ? other.attachedRigidbody.transform
            : other.transform;

        HandlePlayerHit(player);
    }

    private void HandlePlayerHit(Transform player)
    {
        // TODO: 플레이어의 데미지 스크립트가 정해지면 아래에 연결하세요.
        // var receiver = player.GetComponentInChildren<실제데미지스크립트>();
        // if (receiver != null)
        //     receiver.실제데미지메서드();
    }
}
