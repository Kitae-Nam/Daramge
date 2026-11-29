#if UNITY_EDITOR
using System.Collections;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Combat;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Health;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Chess.Summons;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Chess.Weapons;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Patterns;
using Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Movement;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Members.CWH.SCRIPTS.Bosses.Tests
{
    /// <summary>사용자가 여는 최종 씬 자체의 연결과 NavMesh 등록 순서를 검사한다.</summary>
    public sealed class PhaseOneDemoSceneTests
    {
        private Scene _loaded;
        private Keyboard _testKeyboard;
        [UnityTest]
        public IEnumerator SavedDemoBootsWithTargetNavigationAndRequiredPatterns()
        {
            _loaded = EditorSceneManager.LoadSceneInPlayMode("Assets/Members/CWH/SCENCES/PhaseOne_Playground.unity",
                new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null; yield return null;
            BossTarget target = null;
            foreach (GameObject root in _loaded.GetRootGameObjects())
                if (root.TryGetComponent(out BossTarget found)) target = found;
            Assert.That(target, Is.Not.Null);
            Assert.That(target.HasTarget, Is.True);
            Assert.That(target.GetComponents<ChessKingGridMovement>().Length, Is.EqualTo(1));
            var movementController = target.GetComponent<Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Common.Movement.BossMovementStateController>();
            var serialized = new UnityEditor.SerializedObject(movementController);
            Assert.That(serialized.FindProperty("_movementDriver").objectReferenceValue,
                Is.SameAs(target.GetComponent<ChessKingGridMovement>()), "테스트 씬도 실제 그리드 이동기를 제어해야 합니다.");
            Assert.That(target.GetComponent<NavMeshAgent>().isOnNavMesh, Is.True);
            // 필수 다섯 종류를 검사하되, 별도로 추가한 기술 변형까지 금지하지 않는다.
            Assert.That(target.GetComponent<MeleeComboPattern>(), Is.Not.Null);
            Assert.That(target.GetComponent<SummonPattern>(), Is.Not.Null);
            Assert.That(target.GetComponent<DashPattern>(), Is.Not.Null);
            Assert.That(target.GetComponent<SwordThrowPattern>(), Is.Not.Null);
            Assert.That(target.GetComponent<RoarPattern>(), Is.Not.Null);
            Assert.That(target.GetComponent<PhaseOneBrain>().enabled, Is.True);
            Assert.That(target.GetComponent<BossPhaseController>().CurrentPhase, Is.EqualTo(1));
            var runner = target.GetComponent<BossPatternRunner>();
            float deadline = Time.time + 5f;
            while (runner.CurrentPattern == null && Time.time < deadline) yield return null;
            Assert.That(runner.CurrentPattern, Is.Not.Null, "완성 씬의 자동 AI가 실제 공격을 시작해야 합니다.");
        }
        [UnityTest]
        public IEnumerator ChairPuzzleSpawnsAFreshKingAfterPlayerDeath() =>
            VerifyChairBossRetry("Assets/Members/CWH/SCENCES/DEV_SCENE_3.unity", false);

        [UnityTest]
        public IEnumerator MainSceneChairBlocksGateTheKingAndAllowARetry() =>
            VerifyChairBossRetry("Assets/Members/KU/01.Scene/Main___Scene.unity", true);

        private IEnumerator VerifyChairBossRetry(string scenePath, bool hasChairBlocks)
        {
            // 배치 모드에도 씬의 키보드 입력 모듈이 참조할 장치를 제공한다.
            if (Keyboard.current == null) _testKeyboard = InputSystem.AddDevice<Keyboard>();
            // 씬의 기존 HitFeedback 설정에서 발생하는 색상 속성 오류만 허용한다.
            LogAssert.Expect(LogType.Error, "Material 'Dark_Gray (Instance)' with Shader 'Universal Render Pipeline/Lit' doesn't have a color property ''");
            _loaded = EditorSceneManager.LoadSceneInPlayMode(scenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;
            var encounterType = System.Type.GetType("CWH.SCRIPTS.Cinematics.ChairBossEncounter, Assembly-CSharp");
            Assert.That(encounterType, Is.Not.Null);
            var encounter = (MonoBehaviour)Object.FindFirstObjectByType(encounterType);
            Assert.That(encounter, Is.Not.Null);
            var setup = new UnityEditor.SerializedObject(encounter);
            var intro = (PlayableDirector)setup.FindProperty("_intro").objectReferenceValue;
            var animatorTrack = setup.FindProperty("_animatorTrack").objectReferenceValue;
            var characters = (Component)setup.FindProperty("_characters").objectReferenceValue;
            int playerIndex = (int)characters.GetType().GetProperty("CurrentIndex").GetValue(characters);
            var player = (Component)characters.GetType().GetMethod("GetPlayer").Invoke(characters, new object[] { playerIndex });
            var playerHealth = player.GetType().GetProperty("Health").GetValue(player);
            var isDead = player.GetType().GetProperty("IsDead");
            var chairType = System.Type.GetType("CoopChairPuzzle, Assembly-CSharp");
            var bossTemplate = (BossHealth)setup.FindProperty("_bossTemplate").objectReferenceValue;
            Assert.That(bossTemplate.gameObject.activeSelf, Is.False);
            Assert.That(ActiveKing(), Is.Null);
            var arena = new UnityEditor.SerializedObject(setup.FindProperty("_arenaWalls").objectReferenceValue);
            var wallRefs = arena.FindProperty("objs");
            var walls = new GameObject[wallRefs.arraySize];
            for (int i = 0; i < walls.Length; i++)
                walls[i] = (GameObject)wallRefs.GetArrayElementAtIndex(i).objectReferenceValue;
            Assert.That(walls, Has.Length.EqualTo(4));
            foreach (var wall in walls) Assert.That(wall.activeSelf, Is.False);

            if (hasChairBlocks)
            {
                var chair = (MonoBehaviour)Object.FindFirstObjectByType(chairType);
                var required = new UnityEditor.SerializedObject(chair).FindProperty("requiredBlocks");
                var tryPull = chairType.GetMethod("TryPullChair");
                var blockType = System.Type.GetType("BreakableWall, Assembly-CSharp");
                Assert.That(required.arraySize, Is.EqualTo(2));
                Assert.That(tryPull.Invoke(chair, null), Is.False);
                for (int i = 0; i < required.arraySize; i++)
                {
                    var block = (GameObject)required.GetArrayElementAtIndex(i).objectReferenceValue;
                    // 실제 공격으로 사라지는 오브젝트가 의자의 잠금 조건이어야 한다.
                    var breakable = block.GetComponent(blockType);
                    Assert.That(breakable, Is.Not.Null);
                    blockType.GetMethod("Break").Invoke(breakable, null);
                    yield return null;
                    if (i == 0) Assert.That(tryPull.Invoke(chair, null), Is.False);
                }
            }

            // QuickOutline이 최초 등장 때 기존 Read/Write 비활성 모델을 한 번씩 등록한다.
            foreach (string mesh in new[] { "Handle_low.006", "White_King_mesh" })
                foreach (string attribute in new[] { "vertices", "normals", "uv4" })
                    LogAssert.Expect(LogType.Error,
                        $"Not allowed to access {attribute} on mesh '{mesh}' (isReadable is false; Read/Write must be enabled in import settings)");
            yield return SolveChair();
            var first = ActiveKing();
            Assert.That(first, Is.Not.Null);
            foreach (var wall in walls) Assert.That(wall.activeSelf, Is.True);
            Assert.That(intro.GetGenericBinding(animatorTrack), Is.TypeOf<Animator>());
            Assert.That(((Animator)intro.GetGenericBinding(animatorTrack)).transform.IsChildOf(first.transform), Is.True);
            int swordCount = first.GetComponent<BossSwordInventory>().LivingCount;
            Assert.That(swordCount, Is.GreaterThan(0));
            first.ReceiveDamage(first.MaxHealth * .1f);
            Assert.That(first.HealthRatio, Is.LessThan(1f));

            playerHealth.GetType().GetMethod("ApplyDamage").Invoke(playerHealth, new object[] { 10000f });
            Assert.That(isDead.GetValue(player), Is.True);
            yield return null;
            Assert.That(ActiveKing(), Is.Null);
            Assert.That(first == null, Is.True);
            foreach (var wall in walls) Assert.That(wall.activeSelf, Is.False);
            float reviveDeadline = Time.realtimeSinceStartup + 15f;
            while ((bool)isDead.GetValue(player) && Time.realtimeSinceStartup < reviveDeadline) yield return null;
            Assert.That(isDead.GetValue(player), Is.False);
            yield return null;
            yield return SolveChair();
            var second = ActiveKing();
            Assert.That(second, Is.Not.Null);
            Assert.That(second.HealthRatio, Is.EqualTo(1f));
            Assert.That(second.GetComponent<BossPhaseController>().CurrentPhase, Is.EqualTo(1));
            Assert.That(second.GetComponent<BossSwordInventory>().LivingCount, Is.EqualTo(swordCount));
            Assert.That(((Animator)intro.GetGenericBinding(animatorTrack)).transform.IsChildOf(second.transform), Is.True);
            if (hasChairBlocks)
            {
                var grid = second.GetComponent<ChessBoardGrid>();
                Assert.That(new UnityEditor.SerializedObject(grid).FindProperty("_visualSurface").objectReferenceValue, Is.Not.Null);
                Assert.That(second.GetComponent<NavMeshAgent>().isOnNavMesh, Is.True);
                yield return VerifyPhaseTwoSummon(second, grid, intro);
                second.ReceiveDamage(second.MaxHealth);
                Assert.That(second.IsDead, Is.True);
                foreach (var wall in walls) Assert.That(wall.activeSelf, Is.False);
            }

            BossHealth ActiveKing()
            {
                foreach (var root in _loaded.GetRootGameObjects())
                    if (root.activeInHierarchy && root.TryGetComponent(out BossHealth health)) return health;
                return null;
            }

            IEnumerator SolveChair()
            {
                var chair = (MonoBehaviour)Object.FindFirstObjectByType(chairType);
                Assert.That(chair, Is.Not.Null);
                Assert.That(chairType.GetProperty("IsCompleted").GetValue(chair), Is.False);
                chairType.GetField("moveDuration", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .SetValue(chair, .01f);
                Assert.That(chairType.GetMethod("TryPullChair").Invoke(chair, null), Is.True);
                float deadline = Time.realtimeSinceStartup + 2f;
                while (ActiveKing() == null && Time.realtimeSinceStartup < deadline) yield return null;
            }
        }

        private static IEnumerator VerifyPhaseTwoSummon(BossHealth king, ChessBoardGrid grid, PlayableDirector intro)
        {
            // 공격 선택 시점만 제어하고, 페이즈 전환과 소환은 씬의 실제 컴포넌트를 실행한다.
            king.GetComponent<PhaseOneBrain>().enabled = false;
            intro.Stop();
            king.ReceiveDamage(king.MaxHealth * .45f);
            Assert.That(king.GetComponent<BossPhaseController>().CurrentPhase, Is.EqualTo(2));
            var gate = king.GetComponent<BossCombatGate>();
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!gate.IsOpen && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(gate.IsOpen, Is.True);

            var inventory = king.GetComponent<BossSwordInventory>();
            Assert.That(inventory.LivingCount, Is.EqualTo(6));
            foreach (var sword in inventory.Swords)
            {
                Assert.That(sword.TryLaunch(), Is.True);
                Assert.That(sword.TryEmbed(), Is.True);
                Assert.That(sword.TryBreak(), Is.True);
            }
            var runner = king.GetComponent<BossPatternRunner>();
            var expected = king.GetComponent<ChessSummonCatalog>().Select(null, null);
            Assert.That(expected.Kind, Is.EqualTo(ChessMinionKind.Colossus));
            Assert.That(runner.TryRun(king.GetComponent<SummonPattern>()), Is.True);
            var roster = king.GetComponent<BossSummonRoster>();
            deadline = Time.realtimeSinceStartup + 5f;
            while (roster.LivingCount == 0 && runner.CurrentPattern != null && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(roster.LivingCount, Is.EqualTo(expected.SummonCount));
            var occupied = new System.Collections.Generic.HashSet<Vector2Int>();
            foreach (var minion in Object.FindObjectsByType<ChessMinion>(FindObjectsSortMode.None))
            {
                Assert.That(minion.Kind, Is.EqualTo(expected.Kind));
                Assert.That(minion.GetComponent<NavMeshAgent>().isOnNavMesh, Is.True);
                Vector3 spawn = minion.transform.position;
                Vector2Int cell = grid.WorldToCell(spawn);
                Vector3 center = grid.CellToWorld(cell);
                Assert.That(occupied.Add(cell), Is.True);
                Assert.That(spawn.x, Is.EqualTo(center.x).Within(.05f));
                Assert.That(spawn.z, Is.EqualTo(center.z).Within(.05f));
                minion.GetComponent<BreakableHealth>().ReceiveDamage(10000f);
            }
            var groggy = king.GetComponent<BossGroggyController>();
            Assert.That(groggy.IsGroggy, Is.True);
            groggy.ExitGroggy();
            Assert.That(inventory.LivingCount, Is.EqualTo(6));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_loaded.IsValid() && _loaded.isLoaded) yield return SceneManager.UnloadSceneAsync(_loaded);
            if (_testKeyboard != null) InputSystem.RemoveDevice(_testKeyboard);
        }
    }
}
#endif
