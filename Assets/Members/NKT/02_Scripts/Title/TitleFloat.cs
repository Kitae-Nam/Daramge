using UnityEngine;

namespace NKT.Title
{
    //UI(로고 등)가 위아래로 살랑살랑 떠 있는 연출.
    public class TitleFloat : MonoBehaviour
    {
        [SerializeField] private float height = 8f;
        [SerializeField] private float period = 3.5f;
        [SerializeField] private float tiltAngle = 1.2f;

        private RectTransform _rect;
        private Vector2 _basePosition;

        private void Start()
        {
            _rect = (RectTransform)transform;
            _basePosition = _rect.anchoredPosition;
        }

        private void Update()
        {
            float phase = Time.unscaledTime * Mathf.PI * 2f / Mathf.Max(0.1f, period);
            _rect.anchoredPosition = _basePosition + Vector2.up * (Mathf.Sin(phase) * height);
            _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase * 0.5f) * tiltAngle);
        }
    }
}
