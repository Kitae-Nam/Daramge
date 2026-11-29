using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Chess.Weapons;
using UnityEngine;

namespace Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Chess.AI
{
    /// <summary>
    /// 1페이즈의 누적 검 파괴 횟수만 관리한다.
    /// 검의 이동·보상과 페이즈 전환 연출은 각 담당 컴포넌트에 맡긴다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PhaseOneSwordBreakTransition : MonoBehaviour
    {
        private const int RequiredBreakCount = 4;
        private BossSwordController _swords;
        private BossPhaseController _phase;

        public int BrokenSwordCount { get; private set; }

        private void Awake()
        {
            _swords = GetComponent<BossSwordController>();
            _phase = GetComponent<BossPhaseController>();
        }

        private void OnEnable()
        {
            if (_swords != null) _swords.SwordBroken += HandleSwordBroken;
        }

        private void OnDisable()
        {
            if (_swords != null) _swords.SwordBroken -= HandleSwordBroken;
            // 비활성화는 새 전투 시작이 아니다. 누적 횟수는 초기화하지 않는다.
        }

        private void HandleSwordBroken()
        {
            if (_phase == null || _phase.CurrentPhase != 1) return;
            BrokenSwordCount++;
            if (BrokenSwordCount >= RequiredBreakCount) _phase.TryEnterPhaseTwo();
        }
    }
}
