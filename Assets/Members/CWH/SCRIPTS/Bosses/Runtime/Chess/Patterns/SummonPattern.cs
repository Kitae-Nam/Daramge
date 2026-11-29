using System.Collections;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Chess.Summons;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Chess.Weapons;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Combat;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Health;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Movement;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Telegraphs;
using UnityEngine;

namespace Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Patterns
{
    /// <summary>기물을 선택하고 프리팹에 명시된 수만큼 예고한 뒤 소환한다.</summary>
    [RequireComponent(typeof(BossSummonRoster), typeof(BossTarget), typeof(BossPatternRunner))]
    public sealed class SummonPattern : BossPattern
    {
        [SerializeField] private ChessMinion _pawnPrefab;
        [SerializeField] private ChessMinion _knightPrefab;
        [SerializeField] private AreaTelegraphPresenter _firstWarning;
        [SerializeField] private AreaTelegraphPresenter _secondWarning;
        private BossSummonRoster _roster;
        private BossTarget _target;
        private BossPatternRunner _runner;
        private Vector3[] _points;
        private ChessMinion _chosen;
        private ChessSummonCatalog _catalog;
        private ChessBoardGrid _board;
        private BossPhaseController _phase;
        private BossSwordInventory _inventory;
        private PhaseTwoSwordReplenisher _replenisher;
        private BossGroggyController _groggy;
        private BossHealth _health;
        private BossCombatGate _gate;
        private bool _waveSpawned;
        private bool _restoreAfterGroggy;
        // 검을 모두 잃은 상태에서는 거리나 일반 패턴 점수와 관계없이 소환을 우선한다.
        public override float GetSelectionScore(float targetDistance) => 1000f;
        private void Awake()
        {
            _roster = GetComponent<BossSummonRoster>(); _target = GetComponent<BossTarget>();
            _runner = GetComponent<BossPatternRunner>(); _catalog = GetComponent<ChessSummonCatalog>();
            _board = GetComponent<ChessBoardGrid>();
            _phase = GetComponent<BossPhaseController>();
            _inventory = GetComponent<BossSwordInventory>();
            _replenisher = GetComponent<PhaseTwoSwordReplenisher>();
            _groggy = GetComponent<BossGroggyController>();
            _health = GetComponent<BossHealth>();
            _gate = GetComponent<BossCombatGate>();
        }
        private void OnEnable()
        {
            _roster.WaveEnded += HandleWaveEnded;
            if (_groggy != null) _groggy.Exited += HandleGroggyExited;
        }

        private bool IsPhaseTwo => _phase != null && _phase.CurrentPhase == 2;
        public override bool CanExecute() => base.CanExecute() && !_restoreAfterGroggy &&
            IsPhaseTwo && _inventory != null && _inventory.LivingCount == 0 &&
            _replenisher != null && _groggy != null && _roster.LivingCount == 0 && _target.HasTarget && _board != null &&
            _pawnPrefab != null && _knightPrefab != null && _firstWarning != null && _secondWarning != null &&
            (_gate == null || _gate.IsOpen);
        public override void BeginWarning()
        {
            _chosen = _catalog != null ? _catalog.Select(_pawnPrefab, _knightPrefab)
                : (Random.value < 0.5f ? _pawnPrefab : _knightPrefab);
            if (!ChessSummonPlacement.TryFind(_board, transform.position, _target.Target.position, _chosen, out _points))
            {
                _runner.CancelCurrentPattern();
                return;
            }
            _firstWarning.Show(_points[0], Vector3.forward, 1.6f);
            if (_points.Length == 2) _secondWarning.Show(_points[1], Vector3.forward, 1.6f);
            base.BeginWarning();
        }
        public override void UpdateWarningProgress(float progress) { _firstWarning.SetProgress(progress); _secondWarning.SetProgress(progress); }
        public override void EndWarning() { _firstWarning.Hide(); _secondWarning.Hide(); base.EndWarning(); }
        public override IEnumerator Execute()
        {
            if (_points == null || _points.Length == 0 || !CanExecute()) yield break;
            for (int i = 0; i < _points.Length; i++)
            {
                ChessMinion minion = Instantiate(_chosen, _points[i], Quaternion.identity);
                _roster.Register(minion);
                // 둘이 동시에 공격하지 않도록 최초 대기 시간도 다르게 준다.
                minion.Initialize(_target.Target, 2f + i * 1.4f, _runner);
            }
            _waveSpawned = true;
            GetComponent<BossCombatPresentation>()?.PlayImpact();
        }

        private void HandleWaveEnded(bool allDefeated)
        {
            if (!_waveSpawned) return;
            _waveSpawned = false;
            if (!allDefeated || !IsPhaseTwo || _health.IsDead || (_gate != null && !_gate.IsOpen)) return;
            // 이 소환전이 연 그로기만 검 복구를 예약한다.
            _restoreAfterGroggy = true;
            if (!_groggy.TryEnterGroggy()) _restoreAfterGroggy = false;
        }

        private void HandleGroggyExited()
        {
            if (!_restoreAfterGroggy) return;
            _restoreAfterGroggy = false;
            if (IsPhaseTwo && !_health.IsDead && _groggy.isActiveAndEnabled)
                _replenisher.ReplenishAfterSummon();
        }
        public override void Cleanup() { if (_firstWarning != null) _firstWarning.Hide(); if (_secondWarning != null) _secondWarning.Hide(); _points = null; }
        private void OnDisable()
        {
            _roster.WaveEnded -= HandleWaveEnded;
            if (_groggy != null) _groggy.Exited -= HandleGroggyExited;
            _waveSpawned = _restoreAfterGroggy = false;
            if (_runner != null && _runner.CurrentPattern == this) _runner.CancelCurrentPattern();
        }
#if UNITY_EDITOR
        [ContextMenu("테스트/기물 소환 요청")]
        private void TestRun() { if (Application.isPlaying) _runner.TryRun(this); }
#endif
    }
}
