using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NKT.Title
{
    //타이틀 메뉴. 위/아래(W/S, 방향키, 패드)로 고르고 Enter/Space/패드 South로 실행한다.
    //선택 표시(알약)는 고른 항목 위치로 부드럽게 따라간다.
    public class TitleMenu : MonoBehaviour
    {
        [SerializeField] private TitleMenuItem[] items;
        [Tooltip("선택된 항목 뒤에 깔리는 알약 모양 표시")]
        [SerializeField] private RectTransform highlight;
        [SerializeField] private float highlightSpeed = 16f;

        [Header("연출")]
        [Tooltip("로고와 메뉴 전체. 시작할 때 서서히 나타난다.")]
        [SerializeField] private CanvasGroup content;
        [Tooltip("화면 전체를 덮는 검은 이미지. 시작 페이드인과 씬 전환에 쓴다.")]
        [SerializeField] private Image fadeImage;
        [SerializeField] private float fadeInTime = 1.2f;
        [SerializeField] private float contentDelay = 0.4f;
        [SerializeField] private float fadeOutTime = 0.6f;

        [Header("동작")]
        [Tooltip("게임 시작 시 불러올 씬 이름. Build Settings에 들어 있어야 한다.")]
        [SerializeField] private string gameSceneName = "Main___Scene";
        [Tooltip("설정 메뉴를 눌렀을 때. 설정 화면을 만들면 여기에 연결한다.")]
        [SerializeField] private UnityEvent onSettings;

        private int _index;
        private bool _busy;

        private void Awake()
        {
            //항목 오브젝트를 지우고 배열을 안 고쳐도 동작하도록 빈 칸은 뺀다.
            items = System.Array.FindAll(items, item => item != null);
            for (int i = 0; i < items.Length; i++)
                items[i].Setup(this, i);
        }

        private void Start()
        {
            Select(0);
            if (highlight != null && items.Length > 0)
                highlight.anchoredPosition = items[0].Rect.anchoredPosition; //처음엔 바로 붙인다
            StartCoroutine(IntroRoutine());
        }

        private void Update()
        {
            MoveHighlight();
            if (_busy) return;

            if (PressedUp()) Select((_index - 1 + items.Length) % items.Length);
            else if (PressedDown()) Select((_index + 1) % items.Length);
            else if (PressedSubmit()) Submit();
        }

        public void Select(int index)
        {
            if (_busy || items.Length == 0) return;

            _index = Mathf.Clamp(index, 0, items.Length - 1);
            for (int i = 0; i < items.Length; i++)
                items[i].SetSelected(i == _index);
        }

        public void Submit()
        {
            if (_busy || items.Length == 0) return;

            switch (items[_index].Action)
            {
                case TitleMenuAction.StartGame:
                    StartCoroutine(LoadGameRoutine());
                    break;
                case TitleMenuAction.Settings:
                    if (onSettings.GetPersistentEventCount() == 0)
                        Debug.Log("[Title] 설정 화면이 아직 연결되지 않았습니다. TitleMenu의 onSettings에 연결하세요.", this);
                    onSettings?.Invoke();
                    break;
                case TitleMenuAction.Quit:
                    Quit();
                    break;
            }
        }

        private void MoveHighlight()
        {
            if (highlight == null || items.Length == 0) return;

            float t = 1f - Mathf.Exp(-highlightSpeed * Time.unscaledDeltaTime);
            highlight.anchoredPosition = Vector2.Lerp(highlight.anchoredPosition, items[_index].Rect.anchoredPosition, t);
        }

        private IEnumerator IntroRoutine()
        {
            _busy = true;
            if (content != null) content.alpha = 0f;
            SetFade(1f);

            yield return Fade(1f, 0f, fadeInTime);
            yield return new WaitForSecondsRealtime(contentDelay);

            if (content != null)
            {
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.6f)
                {
                    content.alpha = Mathf.SmoothStep(0f, 1f, t);
                    yield return null;
                }
                content.alpha = 1f;
            }
            _busy = false;
        }

        private IEnumerator LoadGameRoutine()
        {
            if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
            {
                Debug.LogError($"[Title] '{gameSceneName}' 씬을 불러올 수 없습니다. File > Build Profiles(Build Settings)의 씬 목록에 추가하세요.", this);
                yield break;
            }

            _busy = true;
            yield return Fade(0f, 1f, fadeOutTime);
            SceneManager.LoadScene(gameSceneName);
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            if (fadeImage == null) yield break;

            fadeImage.raycastTarget = true; //페이드 중에는 클릭을 막는다
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duration))
            {
                SetFade(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            SetFade(to);
            fadeImage.raycastTarget = to > 0.01f;
        }

        private void SetFade(float alpha)
        {
            if (fadeImage == null) return;
            Color c = fadeImage.color;
            c.a = alpha;
            fadeImage.color = c;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static bool PressedUp()
        {
            Keyboard k = Keyboard.current;
            Gamepad g = Gamepad.current;
            return (k != null && (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame))
                   || (g != null && (g.dpad.up.wasPressedThisFrame || g.leftStick.up.wasPressedThisFrame));
        }

        private static bool PressedDown()
        {
            Keyboard k = Keyboard.current;
            Gamepad g = Gamepad.current;
            return (k != null && (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame))
                   || (g != null && (g.dpad.down.wasPressedThisFrame || g.leftStick.down.wasPressedThisFrame));
        }

        private static bool PressedSubmit()
        {
            Keyboard k = Keyboard.current;
            Gamepad g = Gamepad.current;
            return (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame))
                   || (g != null && g.buttonSouth.wasPressedThisFrame);
        }
    }
}
