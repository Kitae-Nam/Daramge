using UnityEngine;

namespace NKT.Title
{
    //타이틀 카메라가 숨 쉬듯 천천히 흔들린다. 시작 위치/회전을 기준으로 살짝만 움직인다.
    public class TitleCameraDrift : MonoBehaviour
    {
        [SerializeField] private Vector3 positionAmplitude = new Vector3(0.25f, 0.12f, 0f);
        [SerializeField] private Vector3 rotationAmplitude = new Vector3(0.6f, 1.2f, 0f);
        [Tooltip("한 번 왕복하는 데 걸리는 시간(초)")]
        [SerializeField] private float period = 14f;

        private Vector3 _basePosition;
        private Quaternion _baseRotation;

        private void Start()
        {
            _basePosition = transform.localPosition;
            _baseRotation = transform.localRotation;
        }

        private void LateUpdate()
        {
            float w = Mathf.PI * 2f / Mathf.Max(0.1f, period);
            float time = Time.unscaledTime;
            //축마다 주기를 조금씩 달리해서 같은 궤적을 반복하는 느낌을 줄인다.
            Vector3 wave = new Vector3(Mathf.Sin(time * w), Mathf.Sin(time * w * 0.73f + 1.3f), Mathf.Sin(time * w * 0.51f + 2.1f));

            transform.localPosition = _basePosition + Vector3.Scale(wave, positionAmplitude);
            transform.localRotation = _baseRotation * Quaternion.Euler(Vector3.Scale(new Vector3(wave.y, wave.x, wave.z), rotationAmplitude));
        }
    }
}
