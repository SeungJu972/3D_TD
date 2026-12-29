using UnityEngine;
using UnityEngine.UI;

namespace LowPolyTD.Game
{
    /// <summary>
    /// 타이틀 화면(TitleUI 프리팹)의 UI 참조 모음. 프리팹 루트에 붙어 있음. 로직은 TitleScreen에 있음.
    /// 위치, 크기, 색은 프리팹에서 자유롭게 수정 가능. 아래 참조 연결만 유지할 것.
    /// </summary>
    // 필드명을 바꾸면 프리팹의 참조 연결이 끊김. 변경 시 FormerlySerializedAs 사용
    public class TitleView : MonoBehaviour
    {
        // 실행 중 갱신되는 것은 summary뿐. title, subtitle, hint는 프리팹 문구가 그대로 표시됨
        [Header("Texts")]
        public Text title;
        public Text subtitle;
        public Text summary;
        public Text hint;

        // continueButton은 세이브가 있을 때만 표시 (TitleScreen.RefreshUI)
        [Header("Menu")]
        public Button continueButton;
        public Button selectButton;
        public Button resetButton;
        public Button quitButton;

        [Header("Popups")]
        public UIDialog dialog;
        public UIToast toast;

        // 프리팹 최초 생성용 (TDProjectSetup). 씬에 UI 연결이 없을 때는 TitleScreen이 임시 UI로도 사용
        // 프리팹이 이미 있으면 여기를 고쳐도 반영 안 됨. 프리팹을 직접 수정하거나 Rebuild UI Prefabs 실행 (직접 고친 내용은 사라짐)
        public static TitleView Build()
        {
            var canvas = UIKit.NewCanvas("TitleUI");
            var root = canvas.transform;
            var v = canvas.gameObject.AddComponent<TitleView>();
            var top = new Vector2(0.5f, 1f);

            // 게임 제목. 변경 시 TitleUI 프리팹의 문구도 같이 수정
            v.title = UIKit.NewLabel("Title", root, "FLOATING BASTION", 58, TextAnchor.MiddleCenter, UIKit.TextColor, FontStyle.Bold);
            v.title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Anchor(v.title.rectTransform, top, top, new Vector2(0f, -86f), new Vector2(1200f, 80f));
            AddShadow(v.title);

            v.subtitle = UIKit.NewLabel("Subtitle", root, "떠 있는 요새를 지키는 3D 타워 디펜스", 16, TextAnchor.MiddleCenter, UIKit.TextColor);
            UIKit.Anchor(v.subtitle.rectTransform, top, top, new Vector2(0f, -158f), new Vector2(1200f, 30f));
            AddShadow(v.subtitle);

            // Column = 메뉴 패널 + 하단 요약. 이어하기 버튼을 숨기면 패널 높이가 자동으로 줄어듦
            var column = UIKit.NewNode("Column", root);
            UIKit.Anchor(column, top, top, new Vector2(0f, -302f), new Vector2(360f, 300f));
            UIKit.VStack(column.gameObject, 12f, new RectOffset(0, 0, 0, 0));
            UIKit.FitHeight(column.gameObject);

            var menu = UIKit.NewPanel("Menu", column, UIKit.PanelColor);
            UIKit.VStack(menu.gameObject, 10f, new RectOffset(20, 20, 18, 18));
            // 이어하기와 요약 문구는 미리보기용. 실행 시 덮어씀
            v.continueButton = MenuButton("ContinueButton", menu.transform, "이어하기   <size=13>초원 입구 · 웨이브 3</size>", UIButtonStyle.Primary);
            v.selectButton = MenuButton("StageSelectButton", menu.transform, "스테이지 선택", UIButtonStyle.Normal);
            v.resetButton = MenuButton("ResetButton", menu.transform, "기록 초기화", UIButtonStyle.Normal);
            v.quitButton = MenuButton("QuitButton", menu.transform, "종료", UIButtonStyle.Normal);

            v.summary = UIKit.NewLabel("Summary", column, "클리어 0 / 4    <color=#ffd36b>★ 0 / 12</color>", 16, TextAnchor.MiddleCenter, UIKit.TextColor);
            UIKit.Height(v.summary, 24f);
            AddShadow(v.summary);

            // 고정 문구라 TitleScreen.HandleKeys()의 키를 바꾸면 같이 수정
            // Enter의 실제 동작은 세이브가 있으면 이어하기, 없으면 스테이지 선택
            v.hint = UIKit.NewLabel("Hint", root, "Enter: 시작   ·   Esc: 종료", 13, TextAnchor.MiddleLeft, UIKit.SmallTextColor);
            UIKit.Anchor(v.hint.rectTransform, Vector2.zero, Vector2.zero, new Vector2(16f, 8f), new Vector2(600f, 22f));

            // 팝업은 다른 UI 위에 떠야 하므로 마지막에 생성
            v.dialog = UIDialog.Build("ResetDialog", root, 440f);
            v.toast = UIToast.Build(root, 20f);
            return v;
        }

        static Button MenuButton(string name, Transform parent, string label, UIButtonStyle style)
        {
            var b = UIKit.NewButton(name, parent, label, style);
            UIKit.Height(b, 48f);
            return b;
        }

        // 패널 없이 3D 배경 위에 바로 놓이는 글자의 가독성용
        static void AddShadow(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.45f);
            s.effectDistance = new Vector2(2f, -3f);
        }
    }
}