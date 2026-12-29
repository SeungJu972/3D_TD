using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LowPolyTD.Game
{
    public enum UIButtonStyle { Normal, Primary, Card, CardSelected }

    /// <summary>
    /// 전체 화면 공용 uGUI 생성 / 스타일 유틸.
    /// 생성 함수는 View.Build()에서 프리팹을 처음 만들 때 사용. 이후 배치 수정은
    /// 프리팹(Assets/LowPolyTD/UI)에서 직접 할 것. 아래쪽 런타임 유틸은 실행 중에도 계속 쓰임.
    /// </summary>
    public static class UIKit
    {
        /// <summary>UI 좌표 기준 1280x720. 높이는 항상 720이고 폭은 화면 비율에 따라 달라짐 (4:3이면 960).</summary>
        public const float RefWidth = 1280f, RefHeight = 720f;
        // Unity 기본 UI 레이어 번호
        public const int UILayer = 5;

        // ---- 팔레트. 패널과 글자 색은 프리팹에 저장된 값이라 여기를 바꿔도 기존 프리팹에는 반영 안 됨
        public static readonly Color PanelColor = new Color(0.07f, 0.10f, 0.15f, 0.88f);
        public static readonly Color DimColor = new Color(0f, 0f, 0f, 0.5f);
        public static readonly Color CardColor = new Color(0.12f, 0.16f, 0.22f, 0.92f);
        public static readonly Color CardOnColor = new Color(0.20f, 0.33f, 0.50f, 0.96f);
        public static readonly Color ButtonColor = new Color(0.20f, 0.27f, 0.36f, 1f);
        public static readonly Color ButtonHover = new Color(0.27f, 0.36f, 0.48f, 1f);
        public static readonly Color ButtonPressed = new Color(0.14f, 0.20f, 0.28f, 1f);
        public static readonly Color PrimaryColor = new Color(0.95f, 0.70f, 0.25f, 1f);
        public static readonly Color PrimaryHover = new Color(1f, 0.78f, 0.36f, 1f);
        public static readonly Color PrimaryPressed = new Color(0.82f, 0.58f, 0.18f, 1f);
        public static readonly Color DisabledColor = new Color(0.18f, 0.20f, 0.24f, 0.9f);
        public static readonly Color TextColor = Color.white;
        public static readonly Color PrimaryTextColor = new Color(0.16f, 0.10f, 0.02f);
        public static readonly Color DisabledTextColor = new Color(1f, 1f, 1f, 0.38f);
        public static readonly Color SmallTextColor = new Color(0.78f, 0.84f, 0.91f);
        public static readonly Color GoldColor = new Color(1f, 0.83f, 0.42f);

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

#if UNITY_2022_2_OR_NEWER
        // 2022.2부터 내장 폰트 이름이 바뀌어 분기
        const string BuiltinFontName = "LegacyRuntime.ttf";
#else
        const string BuiltinFontName = "Arial.ttf";
#endif
        static Font font;

        /// <summary>Unity 내장 폰트. 한글은 OS 폰트로 대체되므로 OS 폰트를 못 쓰는 플랫폼(WebGL 등)은 한글 폰트를 직접 넣어야 함.</summary>
        public static Font DefaultFont
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>(BuiltinFontName);
                return font;
            }
        }

        // ------------------------------------------------------------------ 오브젝트 생성

        public static Canvas NewCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = UILayer;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f; // 높이 기준. 세로로 긴 화면은 고려하지 않음
            return canvas;
        }

        // 그래픽 없는 빈 노드 (레이아웃, 여백용)
        public static RectTransform NewNode(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UILayer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        // blocksClicks가 true면 PointerOverUI()에 잡혀 월드 클릭도 막음. 장식용은 false로
        public static Image NewPanel(string name, Transform parent, Color color, bool blocksClicks = true)
        {
            var rt = NewNode(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = blocksClicks;
            return img;
        }

        // 가로는 줄바꿈, 세로는 잘리지 않고 넘침
        public static Text NewLabel(string name, Transform parent, string text, int size, TextAnchor align, Color color, FontStyle style = FontStyle.Normal)
        {
            var rt = NewNode(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = color;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>단색 버튼. 자식 Text 이름은 "Label".</summary>
        public static Button NewButton(string name, Transform parent, string label, UIButtonStyle style, int fontSize = 16)
        {
            var img = NewPanel(name, parent, Color.white);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.navigation = new Navigation { mode = Navigation.Mode.None }; // 방향키를 게임 단축키로 쓰므로 UI 이동 끔
            var t = NewLabel("Label", img.transform, label, fontSize, TextAnchor.MiddleCenter, TextColor);
            Stretch(t.rectTransform, 12f, 12f, 4f, 4f);
            SetStyle(b, style);
            return b;
        }

        /// <summary>좌상단 정렬 리치 텍스트가 들어가는 카드 버튼 (스테이지 목록, 타워 상점).</summary>
        public static UICard NewCard(string name, Transform parent, string text, int fontSize, float height)
        {
            var b = NewButton(name, parent, text, UIButtonStyle.Card, fontSize);
            var card = b.gameObject.AddComponent<UICard>();
            card.button = b;
            card.label = b.GetComponentInChildren<Text>(true);
            card.label.alignment = TextAnchor.UpperLeft;
            Stretch(card.label.rectTransform, 14f, 12f, 8f, 8f);
            Height(b, height);
            return card;
        }

        /// <summary>
        /// 전체 화면 반투명 배경(뒤쪽 클릭 차단) + 내용에 맞춰 높이가 늘어나는 중앙 패널.
        /// 반환값은 내용을 넣을 패널. 표시/숨김은 <paramref name="root"/>로 할 것.
        /// </summary>
        public static RectTransform NewModal(string name, Transform parent, float width, out GameObject root)
        {
            var dim = NewPanel(name, parent, DimColor);
            Stretch(dim.rectTransform);
            root = dim.gameObject;
            var panel = NewPanel("Panel", dim.transform, PanelColor);
            Anchor(panel.rectTransform, Mid, Mid, Vector2.zero, new Vector2(width, 200f));
            VStack(panel.gameObject, 10f, new RectOffset(30, 30, 20, 24));
            FitHeight(panel.gameObject);
            return panel.rectTransform;
        }

        // 구 Input Manager용 모듈. Input System 패키지로 옮기면 InputSystemUIInputModule로 교체
        public static GameObject NewEventSystem()
        {
            return new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        /// <summary>씬에 EventSystem이 없으면 생성. 없으면 버튼 클릭이 동작하지 않음.</summary>
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
#if UNITY_2022_2_OR_NEWER
            var existing = Object.FindAnyObjectByType<EventSystem>();
#else
            var existing = Object.FindObjectOfType<EventSystem>();
#endif
            if (existing == null) NewEventSystem();
        }

        // ------------------------------------------------------------------ 레이아웃

        /// <summary>부모의 한 점에 고정 (축마다 0~1).</summary>
        public static RectTransform Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>여백만 남기고 부모를 채움. 인자 순서: 좌, 우, 상, 하.</summary>
        public static RectTransform Stretch(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = Mid;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static VerticalLayoutGroup VStack(GameObject go, float spacing, RectOffset padding)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HStack(GameObject go, float spacing, RectOffset padding, bool expandWidth)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = padding;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = expandWidth;
            h.childForceExpandHeight = true;
            return h;
        }

        /// <summary>레이아웃 내용에 맞춰 높이 자동 조절. sizeDelta로 준 높이는 무시됨.</summary>
        public static void FitHeight(GameObject go)
        {
            var f = go.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        static LayoutElement Element(Component c)
        {
            var e = c.GetComponent<LayoutElement>();
            return e != null ? e : c.gameObject.AddComponent<LayoutElement>();
        }

        // min과 preferred를 같이 지정하므로 사실상 고정 높이. Text에 걸면 글이 길어져도 늘어나지 않고 아래로 넘침
        public static void Height(Component c, float height)
        {
            var e = Element(c);
            e.minHeight = height;
            e.preferredHeight = height;
        }

        // Height()와 같은 방식의 고정 폭
        public static void Width(Component c, float width)
        {
            var e = Element(c);
            e.minWidth = width;
            e.preferredWidth = width;
        }

        // 남는 폭을 나눠 갖는 비율
        public static void Flexible(Component c, float weight)
        {
            Element(c).flexibleWidth = weight;
        }

        // ------------------------------------------------------------------ 런타임 유틸

        // 실행 중에도 호출되므로 해당 버튼은 프리팹에서 바꾼 색이 덮어써짐. 버튼 색은 위 팔레트에서 수정할 것
        // 라벨 색이 interactable에 따라 달라지니 interactable을 먼저 바꾸고 호출 (Configure() 참고)
        public static void SetStyle(Button b, UIButtonStyle style)
        {
            if (b == null) return;
            Color normal, hover, pressed, text = TextColor;
            switch (style)
            {
                case UIButtonStyle.Primary:
                    normal = PrimaryColor; hover = PrimaryHover; pressed = PrimaryPressed; text = PrimaryTextColor;
                    break;
                case UIButtonStyle.Card:
                    normal = CardColor; hover = ButtonColor; pressed = ButtonPressed;
                    break;
                case UIButtonStyle.CardSelected:
                    normal = CardOnColor; hover = CardOnColor; pressed = CardOnColor;
                    break;
                default:
                    normal = ButtonColor; hover = ButtonHover; pressed = ButtonPressed;
                    break;
            }
            var cb = b.colors;
            cb.normalColor = normal;
            cb.highlightedColor = hover;
            cb.pressedColor = pressed;
            cb.selectedColor = normal;
            cb.disabledColor = DisabledColor;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.06f;
            b.colors = cb;
            var label = Label(b);
            if (label != null) label.color = b.interactable ? text : DisabledTextColor;
        }

        // 자식 중 첫 번째 Text를 라벨로 간주. 버튼에 Text를 추가할 때는 Label보다 뒤에 둘 것
        public static Text Label(Button b)
        {
            return b != null ? b.GetComponentInChildren<Text>(true) : null;
        }

        public static void SetText(Button b, string text)
        {
            var label = Label(b);
            if (label != null) label.text = text;
        }

        /// <summary>문구, 스타일, 활성 여부를 한 번에 설정.</summary>
        public static void Configure(Button b, string text, UIButtonStyle style, bool interactable = true)
        {
            if (b == null) return;
            b.interactable = interactable;
            SetText(b, text);
            SetStyle(b, style);
        }

        /// <summary>
        /// 클릭 핸들러 추가. 클릭 후 선택을 해제해 Enter / Space가 마지막 버튼을 다시 누르지 않게 함.
        /// 교체가 아니라 추가이므로 같은 버튼에 두 번 호출하면 두 번 실행됨.
        /// </summary>
        public static void OnClick(Button b, System.Action action)
        {
            if (b == null) return;
            b.onClick.AddListener(() =>
            {
                ClearSelection();
                action();
            });
        }

        public static void ClearSelection()
        {
            var es = EventSystem.current;
            if (es != null) es.SetSelectedGameObject(null);
        }

        /// <summary>마우스가 클릭을 막는 UI 위에 있는지 확인. 터치는 fingerId를 넘겨야 해서 모바일 대응 시 수정 필요.</summary>
        public static bool PointerOverUI()
        {
            var es = EventSystem.current;
            return es != null && es.IsPointerOverGameObject();
        }

        /// <summary><paramref name="index"/>번 항목 반환. 부족하면 첫 항목을 복제하므로 목록이 비어 있으면 예외 발생.</summary>
        public static T EnsureItem<T>(List<T> items, int index) where T : Component
        {
            while (items.Count <= index)
            {
                var source = items[0];
                var copy = Object.Instantiate(source, source.transform.parent);
                copy.name = source.name.TrimEnd(' ', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9') + " " + (items.Count + 1);
                items.Add(copy);
            }
            return items[index];
        }

        /// <summary>앞에서부터 <paramref name="count"/>개만 표시하고 나머지는 숨김.</summary>
        public static void ShowCount<T>(List<T> items, int count) where T : Component
        {
            for (int i = 0; i < items.Count; i++)
                if (items[i] != null) items[i].gameObject.SetActive(i < count);
        }
    }
}