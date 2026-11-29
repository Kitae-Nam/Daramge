using System.Collections;
using CHG._02_Scripts.CombatSystem;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class RailImpactPaddle : MonoBehaviour, IDamageable
{
    [SerializeField] private DashRotationPuzzle rail;
    [SerializeField] private Transform player;
    [SerializeField] private Transform paddleVisual;
    [SerializeField] private int direction = 1;
    [SerializeField, Min(0.1f)] private float noticeDistance = 7f;

    private Quaternion restRotation;
    private Vector3 restScale;
    private Coroutine feedback;

    private void Awake()
    {
        restRotation = paddleVisual.localRotation;
        restScale = paddleVisual.localScale;
    }

    private void LateUpdate()
    {
        if (feedback != null)
            return;

        float wobble = player != null && !rail.IsRotating &&
            (player.position - transform.position).sqrMagnitude < noticeDistance * noticeDistance
                ? Mathf.Sin(Time.time * 4f) * 4f
                : 0f;
        paddleVisual.localRotation = restRotation * Quaternion.Euler(0f, 0f, wobble);
    }

    public void ApplyDamage(DamageData damageData)
    {
        if (damageData.Attacker == null ||
            !rail.TryReceivePaddleHit(damageData.Attacker.transform, direction))
            return;

        if (feedback != null)
            StopCoroutine(feedback);
        feedback = StartCoroutine(PressPaddle());
    }

    private IEnumerator PressPaddle()
    {
        for (float elapsed = 0f; elapsed < 0.28f; elapsed += Time.deltaTime)
        {
            float compression = Mathf.Sin(elapsed / 0.28f * Mathf.PI) * 0.4f;
            paddleVisual.localScale = Vector3.Scale(restScale, new Vector3(1f, 1f, 1f - compression));
            yield return null;
        }
        paddleVisual.localScale = restScale;
        feedback = null;
    }

    private void OnDisable()
    {
        if (feedback != null)
            StopCoroutine(feedback);
        feedback = null;
        if (paddleVisual != null)
        {
            paddleVisual.localRotation = restRotation;
            paddleVisual.localScale = restScale;
        }
    }
}
