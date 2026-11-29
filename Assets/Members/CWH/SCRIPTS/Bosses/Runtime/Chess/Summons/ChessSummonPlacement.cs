using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Daramge.Bosses.Members.CWH.SCRIPTS.Bosses.Runtime.Chess.Summons
{
    /// <summary>소환수의 NavMesh 설정으로 체스판 위에 유효한 등장 위치를 확보한다.</summary>
    internal static class ChessSummonPlacement
    {
        private const float PreferredDistance = 6f;
        private const float CenterTolerance = 0.05f;

        public static bool TryFind(ChessBoardGrid board, Vector3 summoner, Vector3 target,
            ChessMinion prefab, out Vector3[] points)
        {
            points = null;
            if (board == null) return false;

            var agent = prefab.GetComponent<NavMeshAgent>();
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            var occupied = new HashSet<Vector2Int> { board.WorldToCell(summoner), board.WorldToCell(target) };
            var path = new NavMeshPath();
            var found = new List<Vector3>(prefab.SummonCount);
            // 기존 소환 거리와 가까운 칸부터 보고, 자리가 부족하면 다른 유효한 칸도 사용한다.
            foreach (Vector3 center in board.CellCenters.OrderBy(point =>
                         Mathf.Abs(Mathf.Sqrt(HorizontalSquared(point, summoner)) - PreferredDistance)))
            {
                Vector2Int cell = board.WorldToCell(center);
                if (occupied.Contains(cell) || !TryResolve(center, filter, out Vector3 position) ||
                    found.Any(point => HorizontalSquared(point, position) < 4f * agent.radius * agent.radius) ||
                    !NavMesh.CalculatePath(summoner, position, filter, path) ||
                    path.status != NavMeshPathStatus.PathComplete ||
                    !HasExit(board, cell, position, occupied, filter)) continue;

                found.Add(position);
                occupied.Add(cell);
                if (found.Count != prefab.SummonCount) continue;
                points = found.ToArray();
                return true;
            }
            return false;
        }

        private static bool HasExit(ChessBoardGrid board, Vector2Int cell, Vector3 position,
            HashSet<Vector2Int> occupied, NavMeshQueryFilter filter)
        {
            // 인접 칸으로 갈 수 없는 고립된 중심점은 그리드 이동의 출발점으로 쓰지 않는다.
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    Vector2Int next = cell + new Vector2Int(x, y);
                    if (next == cell || !board.Contains(next) || occupied.Contains(next)) continue;
                    if (TryResolve(board.CellToWorld(next), filter, out Vector3 destination) &&
                        !NavMesh.Raycast(position, destination, out _, filter)) return true;
                }
            return false;
        }

        private static bool TryResolve(Vector3 center, NavMeshQueryFilter filter, out Vector3 position)
        {
            position = default;
            if (!NavMesh.SamplePosition(center, out NavMeshHit hit, 0.5f, filter) ||
                HorizontalSquared(center, hit.position) >= CenterTolerance * CenterTolerance) return false;
            // 바닥 높이만 보정해 예고와 실제 등장이 정확히 같은 칸 중앙을 사용하게 한다.
            position = new Vector3(center.x, hit.position.y, center.z);
            return true;
        }

        private static float HorizontalSquared(Vector3 a, Vector3 b)
        {
            Vector3 difference = a - b;
            difference.y = 0f;
            return difference.sqrMagnitude;
        }
    }
}
