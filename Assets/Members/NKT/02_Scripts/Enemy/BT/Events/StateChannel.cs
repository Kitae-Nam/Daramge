using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace NKT.Enemy.BT.Events
{
    // 에셋 생성 메뉴만 에디터에서 표시하고, 채널 타입은 플레이어에서도 사용한다.
#if UNITY_EDITOR
    [CreateAssetMenu(menuName = "Behavior/Event Channels/StateChannel")]
#endif
    [Serializable, GeneratePropertyBag]
    [EventChannelDescription(name: "StateChannel", message: "Change [State]", category: "Events", id: "944b3a520eb8e66e15c9ab98347b52c5")]
    public sealed partial class StateChannel : EventChannel<EnemyState> { }
}
