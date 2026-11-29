using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NKT.Title
{
    //스프라이트 없이 둥근 사각형(채우기 + 점선 테두리)을 그리는 UI 그래픽.
    //radius를 높이의 절반으로 두면 알약 모양, 정사각형이면 원이 된다.
    [RequireComponent(typeof(CanvasRenderer))]
    public class RoundedRectGraphic : MaskableGraphic
    {
        [Header("모양")]
        [SerializeField] private float radius = 24f;
        [SerializeField, Range(2, 16)] private int cornerSegments = 8;
        [SerializeField] private bool fill = true;

        [Header("점선 테두리")]
        [SerializeField] private bool outline;
        [SerializeField] private Color outlineColor = Color.white;
        [SerializeField] private float outlineThickness = 3f;
        [Tooltip("가장자리에서 안쪽으로 들어간 거리")]
        [SerializeField] private float outlineInset = 12f;
        [SerializeField] private float dashLength = 12f;
        [Tooltip("0이면 실선")]
        [SerializeField] private float dashGap = 8f;

        private readonly List<Vector2> _path = new List<Vector2>();

        public float Radius
        {
            get => radius;
            set { radius = value; SetVerticesDirty(); }
        }

        public void SetOutline(Color color, float thickness, float inset, float dash, float gap)
        {
            outline = true;
            outlineColor = color;
            outlineThickness = thickness;
            outlineInset = inset;
            dashLength = dash;
            dashGap = gap;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();

            if (fill && color.a > 0f)
            {
                BuildPath(rect, radius);
                AddFill(vh, rect.center, color);
            }

            if (outline && outlineColor.a > 0f && outlineThickness > 0f)
            {
                Rect inner = new Rect(rect.x + outlineInset, rect.y + outlineInset,
                    rect.width - outlineInset * 2f, rect.height - outlineInset * 2f);
                if (inner.width > 0f && inner.height > 0f)
                {
                    BuildPath(inner, Mathf.Max(0f, radius - outlineInset));
                    AddDashedLine(vh, outlineColor);
                }
            }
        }

        //둥근 사각형 둘레를 시계 반대 방향 점 목록으로 만든다.
        private void BuildPath(Rect rect, float r)
        {
            _path.Clear();
            r = Mathf.Min(r, rect.width * 0.5f, rect.height * 0.5f);

            Vector2[] centers =
            {
                new Vector2(rect.xMax - r, rect.yMax - r), //오른쪽 위
                new Vector2(rect.xMin + r, rect.yMax - r), //왼쪽 위
                new Vector2(rect.xMin + r, rect.yMin + r), //왼쪽 아래
                new Vector2(rect.xMax - r, rect.yMin + r), //오른쪽 아래
            };

            for (int corner = 0; corner < 4; corner++)
            {
                float startAngle = corner * 90f;
                for (int i = 0; i <= cornerSegments; i++)
                {
                    float angle = (startAngle + 90f * i / cornerSegments) * Mathf.Deg2Rad;
                    _path.Add(centers[corner] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r);
                }
            }
        }

        private void AddFill(VertexHelper vh, Vector2 center, Color32 fillColor)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center, fillColor, Vector2.zero);
            foreach (Vector2 point in _path)
                vh.AddVert(point, fillColor, Vector2.zero);

            for (int i = 0; i < _path.Count; i++)
            {
                int a = start + 1 + i;
                int b = start + 1 + (i + 1) % _path.Count;
                vh.AddTriangle(start, a, b);
            }
        }

        //둘레를 따라 걸어가면서 dashLength만큼 그리고 dashGap만큼 건너뛴다.
        private void AddDashedLine(VertexHelper vh, Color32 lineColor)
        {
            bool solid = dashGap <= 0f;
            float pattern = dashLength + Mathf.Max(0f, dashGap);
            float travelled = 0f;
            float half = outlineThickness * 0.5f;

            for (int i = 0; i < _path.Count; i++)
            {
                Vector2 a = _path[i];
                Vector2 b = _path[(i + 1) % _path.Count];
                float segmentLength = Vector2.Distance(a, b);
                if (segmentLength <= 0.0001f) continue;

                Vector2 dir = (b - a) / segmentLength;
                Vector2 normal = new Vector2(-dir.y, dir.x) * half;

                float t = 0f;
                while (t < segmentLength)
                {
                    float phase = solid ? 0f : travelled % pattern;
                    bool drawing = solid || phase < dashLength;
                    float remainInPhase = solid ? segmentLength : drawing ? dashLength - phase : pattern - phase;
                    float step = Mathf.Min(remainInPhase, segmentLength - t);

                    if (drawing)
                        AddQuad(vh, a + dir * t, a + dir * (t + step), normal, lineColor);

                    t += step;
                    travelled += step;
                }
            }
        }

        private static void AddQuad(VertexHelper vh, Vector2 from, Vector2 to, Vector2 normal, Color32 lineColor)
        {
            int start = vh.currentVertCount;
            vh.AddVert(from - normal, lineColor, Vector2.zero);
            vh.AddVert(from + normal, lineColor, Vector2.zero);
            vh.AddVert(to + normal, lineColor, Vector2.zero);
            vh.AddVert(to - normal, lineColor, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            SetVerticesDirty();
        }
#endif
    }
}
