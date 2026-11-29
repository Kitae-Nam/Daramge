using System;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Health;
using UnityEngine;

namespace Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime
{
    /// <summary>체력 조건과 외부 요청에 따른 페이즈 변경을 담당한다. 전환 후에는 1페이즈로 되돌아가지 않는다.</summary>
    [RequireComponent(typeof(BossHealth))]
    public sealed class BossPhaseController : MonoBehaviour
    {
        [SerializeField, Range(0.01f, 0.99f)] private float _phaseTwoThreshold = 0.6f;
        private BossHealth _health;
        public int CurrentPhase { get; private set; } = 1;
        public event Action<int> PhaseChanged;
        private void Awake() => _health = GetComponent<BossHealth>();
        private void OnEnable() { _health.HealthChanged += HandleHealth; HandleHealth(_health.CurrentHealth, _health.MaxHealth); }
        private void OnDisable() => _health.HealthChanged -= HandleHealth;
        private void HandleHealth(float current, float maximum)
        {
            // 치명적인 피해로 체력 조건도 충족했을 때는 전환보다 사망을 우선한다.
            if (current <= 0f)
            {
                if (CurrentPhase == 0) return;
                CurrentPhase = 0;
                PhaseChanged?.Invoke(0);
                return;
            }

            if (current / maximum <= _phaseTwoThreshold) TryEnterPhaseTwo();
        }

        /// <summary>
        /// 체력을 바꾸지 않고 2페이즈 진입을 요청한다.
        /// 체력과 검 파괴 조건이 같은 알림 경로를 사용해 컷신·정리가 중복되지 않게 한다.
        /// </summary>
        public bool TryEnterPhaseTwo()
        {
            if (!isActiveAndEnabled || _health.IsDead || CurrentPhase != 1) return false;
            CurrentPhase = 2;
            PhaseChanged?.Invoke(2);
            return true;
        }
    }
}
