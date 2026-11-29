using UnityEngine;

namespace NKT.Title
{
    //타이틀에 세워둔 캐릭터가 IDLE을 재생하게 한다.
    //게임에서는 플레이어 코드가 IDLE을 틀어주지만, 타이틀에는 그 코드가 없어서 직접 재생한다.
    //여러 캐릭터가 똑같이 움직이지 않도록 시작 시점과 속도를 조금씩 다르게 준다.
    [DisallowMultipleComponent]
    public class TitleCharacterIdle : MonoBehaviour
    {
        [SerializeField] private string stateName = "IDLE";
        [SerializeField] private int layer = 0;
        [SerializeField] private Vector2 speedRange = new Vector2(0.9f, 1.1f);
        [SerializeField] private bool randomStartTime = true;
        [Tooltip("다른 레이어(상호작용 등)의 빈 상태가 포즈를 덮어쓰지 않도록 가중치를 0으로 만든다.")]
        [SerializeField] private bool muteOtherLayers = true;

        private void Start()
        {
            int hash = Animator.StringToHash(stateName);

            foreach (Animator animator in GetComponentsInChildren<Animator>(true))
            {
                if (animator.runtimeAnimatorController == null) continue;

                if (!animator.HasState(layer, hash))
                {
                    Debug.LogWarning($"[TitleCharacterIdle] {animator.name}의 {layer}번 레이어에 '{stateName}' 상태가 없습니다.", animator);
                    continue;
                }

                animator.applyRootMotion = false; //타이틀에서는 제자리에 서 있게
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                if (muteOtherLayers)
                {
                    for (int i = 0; i < animator.layerCount; i++)
                        if (i != layer) animator.SetLayerWeight(i, 0f);
                }

                animator.speed = Random.Range(speedRange.x, speedRange.y);
                animator.Play(hash, layer, randomStartTime ? Random.value : 0f);
            }
        }
    }
}
