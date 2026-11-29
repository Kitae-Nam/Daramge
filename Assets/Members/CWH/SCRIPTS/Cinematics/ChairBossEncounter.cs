using CHG._02_Scripts.Player;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Cinematics;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Combat;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Health;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Map;
using Daramge.BossUI.Members.CWH.SCRIPTS.UI;
using Memebers.CWH.SCRIPTS.TEST;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace CWH.SCRIPTS.Cinematics
{
    /// <summary>의자 완료부터 플레이어의 다음 시도까지 씬의 보스와 표시 연결을 관리한다.</summary>
    [DisallowMultipleComponent]
    public sealed class ChairBossEncounter : MonoBehaviour
    {
        [SerializeField] private CoopChairPuzzle _chairTemplate;
        [SerializeField] private BossHealth _bossTemplate;
        [SerializeField] private Animator _introBossAnimator;
        [SerializeField] private Component _introBossSignalReceiver;
        [SerializeField] private Object _animatorTrack;
        [SerializeField] private Object _signalTrack;
        [SerializeField] private PlayableDirector _intro;
        [SerializeField] private BossPhaseCutscene _phaseCutscene;
        [SerializeField] private BossHealthBarController _healthBar;
        [SerializeField] private TestTakeAll _debugControls;
        [SerializeField] private CharacterChange _characters;
        [SerializeField] private GameObject _puzzleZone;
        [SerializeField] private AppearanceObj _arenaWalls;
        [SerializeField] private UnityEvent _onBossDefeated;

        private CoopChairPuzzle _chair;
        private BossHealth _boss;
        private bool _attemptStarted;
        private bool _initialized;

        private void OnEnable()
        {
            if (_characters != null)
                for (int i = 0; i < _characters.Count; i++)
                    _characters.GetPlayer(i).OnDeath.AddListener(HandlePlayerDeath);
            if (_initialized) ResetAttempt();
        }

        private void Start()
        {
            _initialized = true;
            ResetAttempt();
        }

        private void LateUpdate()
        {
            if (_chair != null && !_attemptStarted && !_chair.gameObject.activeSelf && !CharacterIsDead())
                _chair.gameObject.SetActive(true);
        }

        public void SpawnBoss()
        {
            if (!isActiveAndEnabled || _chair == null || !_chair.IsCompleted || _attemptStarted || CharacterIsDead()) return;
            _attemptStarted = true;
            // 비활성 템플릿에서 복제하면 씬 참조를 유지하면서 체력, 검, 페이즈 상태가 처음부터 초기화된다.
            _boss = InstantiateInEncounterScene(_bossTemplate);
            var receiver = _boss.GetComponentInChildren(_introBossSignalReceiver.GetType(), true);
            // 등장용 Animator와 SignalReceiver는 킹의 Visual 오브젝트를 공유한다.
            var animator = receiver.GetComponent<Animator>();
            BindIntro(animator, receiver);
            if (_phaseCutscene != null) _phaseCutscene.BindBoss(_boss, animator.GetComponent<Renderer>());
            if (_healthBar != null) _healthBar.BindEncounterBoss(_boss, _boss.GetComponent<BossCutsceneGate>());
            if (_debugControls != null) _debugControls.BindBoss(_boss);
            _boss.Died += HandleVictory;
            _chair.gameObject.SetActive(false);
            if (_puzzleZone != null) _puzzleZone.SetActive(false);
            if (_arenaWalls != null) _arenaWalls.TryAppearance();
            _boss.gameObject.SetActive(true);
            _intro.time = 0d;
            _intro.Play();
        }

        public void ResetAttempt()
        {
            if (_chairTemplate == null || _bossTemplate == null || _intro == null) return;
            ClearAttempt();
            if (_arenaWalls != null) _arenaWalls.TryHide();
            if (_puzzleZone != null) _puzzleZone.SetActive(true);
            // 의자도 새 인스턴스로 교체해 퍼즐 완료 플래그와 이동 위치를 함께 초기화한다.
            _chair = InstantiateInEncounterScene(_chairTemplate);
            _chair.gameObject.SetActive(!CharacterIsDead());
        }

        private void HandlePlayerDeath()
        {
            ResetAttempt();
            // 컷신 중 재시작에서 입력 해제 신호가 먼저 와도 플레이어 리스폰이 입력을 돌려줄 때까지 유지한다.
            if (_characters.CurrentIndex >= 0 && _characters.GetPlayer(_characters.CurrentIndex).IsDead)
                _characters.LockInput();
        }

        private void ClearAttempt()
        {
            if (_intro != null && _intro.playableGraph.IsValid()) _intro.Stop();
            if (_phaseCutscene != null) _phaseCutscene.BindBoss(null);
            if (_healthBar != null) _healthBar.BindEncounterBoss(null, null);
            if (_debugControls != null) _debugControls.BindBoss(null);
            BindIntro(_introBossAnimator, _introBossSignalReceiver);
            if (_boss != null)
            {
                _boss.Died -= HandleVictory;
                // 먼저 전투를 닫아 씬 루트로 분리된 투척 검과 소환체에 정리 신호를 보낸다.
                _boss.GetComponent<BossCombatGate>()?.Block(this);
                Remove(_boss.gameObject);
            }
            if (_chair != null) Remove(_chair.gameObject);
            _boss = null;
            _chair = null;
            _attemptStarted = false;
        }

        private void BindIntro(Animator animator, Component receiver)
        {
            if (_intro == null) return;
            _intro.SetGenericBinding(_animatorTrack, animator);
            _intro.SetGenericBinding(_signalTrack, receiver);
        }

        private void HandleVictory()
        {
            if (_chair != null) _chair.gameObject.SetActive(true);
            // 씬의 전투 종료 처리는 이번 시도에 생성된 킹이 쓰러졌을 때만 실행한다.
            _onBossDefeated?.Invoke();
        }

        private bool CharacterIsDead()
        {
            if (_characters == null) return false;
            for (int i = 0; i < _characters.Count; i++)
                if (_characters.GetPlayer(i).IsDead) return true;
            return false;
        }

        private static void Remove(GameObject item)
        {
            item.SetActive(false);
            Destroy(item);
        }

        private T InstantiateInEncounterScene<T>(T template) where T : Component
        {
            var instance = Instantiate(template, template.transform.parent);
            // Additive 로드에서도 시도 오브젝트는 이 씬이 언로드될 때 함께 사라져야 한다.
            if (instance.gameObject.scene != gameObject.scene)
                SceneManager.MoveGameObjectToScene(instance.gameObject, gameObject.scene);
            return instance;
        }

        private void OnDisable()
        {
            if (_characters != null)
                for (int i = 0; i < _characters.Count; i++)
                {
                    var player = _characters.GetPlayer(i);
                    if (player != null) player.OnDeath.RemoveListener(HandlePlayerDeath);
                }
            ClearAttempt();
        }
    }
}
