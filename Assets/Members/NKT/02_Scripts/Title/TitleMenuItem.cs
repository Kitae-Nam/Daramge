using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NKT.Title
{
    public enum TitleMenuAction
    {
        StartGame,
        Settings,
        Quit
    }

    //타이틀 메뉴 한 줄. 마우스를 올리면 선택되고, 클릭하면 실행된다.
    //키보드/패드 입력과 실제 동작은 TitleMenu가 처리한다.
    public class TitleMenuItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        [SerializeField] private TitleMenuAction action;
        [SerializeField] private TextMeshProUGUI label;

        [Header("선택 연출")]
        [SerializeField] private Color normalColor = new Color(0.2f, 0.31f, 0.36f);
        [SerializeField] private Color selectedColor = Color.white;
        [SerializeField] private float selectedScale = 1.08f;
        [SerializeField] private float animSpeed = 14f;

        private TitleMenu _menu;
        private int _index;
        private bool _selected;

        public TitleMenuAction Action => action;
        public RectTransform Rect => (RectTransform)transform;

        public void Setup(TitleMenu menu, int index)
        {
            _menu = menu;
            _index = index;
        }

        public void SetSelected(bool selected) => _selected = selected;

        private void Update()
        {
            float t = 1f - Mathf.Exp(-animSpeed * Time.unscaledDeltaTime); //프레임이 달라도 같은 속도로 따라간다
            float targetScale = _selected ? selectedScale : 1f;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * targetScale, t);

            if (label != null)
                label.color = Color.Lerp(label.color, _selected ? selectedColor : normalColor, t);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_menu != null) _menu.Select(_index);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_menu == null) return;
            _menu.Select(_index);
            _menu.Submit();
        }
    }
}
