using System;
using System.Collections.Generic;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Combat;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Health;
using UnityEngine;

namespace Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Chess.Summons
{
    /// <summary>살아 있는 기물 목록과 소환 보호 배율의 수명을 함께 관리한다.</summary>
    [RequireComponent(typeof(BossHealth))]
    public sealed class BossSummonRoster : MonoBehaviour
    {
        private readonly List<ChessMinion> _living = new List<ChessMinion>();
        private BossHealth _health;
        private BossCombatGate _combatGate;
        private bool _allDefeated;
        public event Action<bool> WaveEnded;
        public int LivingCount => _living.Count;
        public bool IsAttackInProgress => _living.Exists(minion => minion != null && minion.IsAttacking);
        private void Awake() { _health = GetComponent<BossHealth>(); _combatGate = GetComponent<BossCombatGate>(); }
        private void OnEnable()
        {
            _health.Died += Clear;
            if (_combatGate != null) _combatGate.AvailabilityChanged += HandleCombatAvailability;
        }
        private void HandleCombatAvailability(bool open) { if (!open) Clear(); }
        public void Register(ChessMinion minion)
        {
            if (minion == null || _living.Contains(minion)) return;
            if (_living.Count == 0) _allDefeated = true;
            _living.Add(minion);
            minion.Removed += HandleRemoved;
            _health.SetDamageMultiplier(this, 0.5f);
        }
        private void HandleRemoved(ChessMinion minion)
        {
            minion.Removed -= HandleRemoved;
            if (!_living.Remove(minion)) return;
            _allDefeated &= minion.IsDefeated;
            // 마지막 한 마리까지 사라져야 보호를 해제한다. 그로기 배율은 건드리지 않는다.
            if (_living.Count != 0) return;
            _health.RemoveDamageMultiplier(this);
            WaveEnded?.Invoke(_allDefeated);
        }
        public void Clear()
        {
            bool hadMinions = _living.Count > 0;
            while (_living.Count > 0)
            {
                ChessMinion minion = _living[_living.Count - 1];
                _living.RemoveAt(_living.Count - 1);
                if (minion == null) continue;
                minion.Removed -= HandleRemoved;
                minion.Despawn();
            }
            _health.RemoveDamageMultiplier(this);
            // 컷신이나 사망으로 정리한 기물은 처치 보상에 포함하지 않는다.
            if (hadMinions) WaveEnded?.Invoke(false);
        }
        private void OnDisable()
        {
            _health.Died -= Clear;
            if (_combatGate != null) _combatGate.AvailabilityChanged -= HandleCombatAvailability;
            Clear();
        }
    }
}
