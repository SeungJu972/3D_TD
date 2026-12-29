using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LowPolyTD.Game
{
    /// <summary>
    /// 스테이지 선택 화면(StageSelectUI 프리팹)의 UI 참조 모음. 로직은 StageSelectScreen에 있음.
    /// 카드는 샘플로 시작하고, 실행 시 스테이지 수에 맞춰 첫 카드를 복제하거나 남는 카드를 숨김.
    /// </summary>
    // 필드명을 바꾸면 프리팹의 참조 연결이 끊김. 변경 시 FormerlySerializedAs 사용
    public class StageSelectView : MonoBehaviour
    {
        [Header("Header")]
        public Button backButton;
        public Text heading;

        [Header("Stage list")]
        // 현재 StageSelectScreen에서 쓰지 않음. 방향키로 선택해도 자동 스크롤되지 않으니 스테이지가 늘면 여기에 연결
        public ScrollRect listScroll;
        // 인덱스 = StageSelectScreen.stages 순서. 첫 카드가 복제 원본이므로 삭제 금지
        public List<UICard> cards = new List<UICard>();

        [Header("Detail panel")]
        public Text stageName;
        public Text description;
        public Text stats;
        public Text enemies;
        // start와 나머지 3개(continue, newGame, delete)는 동시에 표시되지 않음. 전환은 StageSelectScreen.RefreshUI()
        public Button startButton;
        public Button continueButton;
        public Button newGameButton;
        public Button deleteButton;

        [Header("Popups")]
        public UIDialog dialog;

        // 프리팹 최초 생성용 (TDProjectSetup). 씬에 UI 연결이 없을 때는 StageSelectScreen이 임시 UI로도 사용
        // 프리팹이 이미 있으면 여기를 고쳐도 반영 안 됨. 프리팹을 직접 수정하거나 Rebuild UI Prefabs 실행 (직접 고친 내용은 사라짐)
        // 제목(heading)과 버튼 고정 문구 외의 텍스트는 미리보기용이고 실행 시 덮어씀
        public static StageSelectView Build()
        {
            var canvas = UIKit.NewCanvas("StageSelectUI");
            var root = canvas.transform;
            var v = canvas.gameObject.AddComponent<StageSelectView>();
            var topLeft = new Vector2(0f, 1f);

            v.backButton = UIKit.NewButton("BackButton", root, "← 타이틀", UIButtonStyle.Normal);
            UIKit.Anchor((RectTransform)v.backButton.transform, topLeft, topLeft, new Vector2(20f, -18f), new Vector2(120f, 40f));
            v.heading = UIKit.NewLabel("Heading", root, "스테이지 선택", 24, TextAnchor.MiddleLeft, UIKit.TextColor, FontStyle.Bold);
            UIKit.Anchor(v.heading.rectTransform, topLeft, topLeft, new Vector2(160f, -18f), new Vector2(400f, 40f));

            // ---- 목록: 패널(스크롤) > Viewport(잘라내기) > Content(카드 세로 배치)
            var list = UIKit.NewPanel("StageList", root, UIKit.PanelColor);
            var lrt = list.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(0f, 1f);
            lrt.pivot = topLeft;
            // 목록이 왼쪽 400 폭을 차지함. 폭을 바꾸면 StageSelectScreen의 맵 미리보기 오프셋(x -3.4)도 같이 조정
            lrt.offsetMin = new Vector2(20f, 20f);
            lrt.offsetMax = new Vector2(420f, -72f);

            var viewport = UIKit.NewNode("Viewport", list.transform);
            UIKit.Stretch(viewport, 10f, 10f, 10f, 10f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = UIKit.NewNode("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            // 높이 400은 초기값. 실제 높이는 FitHeight가 카드 수에 맞춰 결정
            content.sizeDelta = new Vector2(0f, 400f);
            UIKit.VStack(content.gameObject, 10f, new RectOffset(0, 0, 0, 0));
            UIKit.FitHeight(content.gameObject);

            v.listScroll = list.gameObject.AddComponent<ScrollRect>();
            v.listScroll.viewport = viewport;
            v.listScroll.content = content;
            v.listScroll.horizontal = false;
            v.listScroll.vertical = true;
            v.listScroll.movementType = ScrollRect.MovementType.Clamped;
            v.listScroll.scrollSensitivity = 30f;

            // 에디터 미리보기용. 실제 이름과 상태는 StageData와 세이브에서 채움
            string[] samples = { "초원 입구", "바위 협곡", "고원 요새", "하늘 성채" };
            for (int i = 0; i < samples.Length; i++)
            {
                string text = "<size=17><b>" + samples[i] + "</b></size>\n<color=#9aa6b2>☆☆☆   아직 도전하지 않음</color>";
                var card = UIKit.NewCard("StageCard " + (i + 1), content, text, 14, 86f);
                if (i == 0) UIKit.SetStyle(card.button, UIButtonStyle.CardSelected);
                v.cards.Add(card);
            }

            // ---- 상세 패널: 우하단 고정, 높이는 내용에 맞춰 늘어남
            var detail = UIKit.NewPanel("Detail", root, UIKit.PanelColor);
            UIKit.Anchor(detail.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 20f), new Vector2(460f, 230f));
            UIKit.VStack(detail.gameObject, 4f, new RectOffset(18, 18, 14, 16));
            UIKit.FitHeight(detail.gameObject);

            v.stageName = UIKit.NewLabel("StageName", detail.transform, "초원 입구", 24, TextAnchor.MiddleLeft, UIKit.TextColor, FontStyle.Bold);
            UIKit.Height(v.stageName, 32f);
            v.description = UIKit.NewLabel("Description", detail.transform, "스테이지 설명이 여기에 들어가요.", 13, TextAnchor.UpperLeft, UIKit.SmallTextColor);
            UIKit.Height(v.description, 44f);
            v.stats = UIKit.NewLabel("Stats", detail.transform, "웨이브 6  ·  시작 골드 300  ·  요새 체력 20", 13, TextAnchor.MiddleLeft, UIKit.SmallTextColor);
            UIKit.Height(v.stats, 22f);
            v.enemies = UIKit.NewLabel("Enemies", detail.transform, "등장: 슬라임, 박쥐", 13, TextAnchor.MiddleLeft, UIKit.SmallTextColor);
            UIKit.Height(v.enemies, 22f);

            var spacer = UIKit.NewNode("Space", detail.transform);
            UIKit.Height(spacer, 8f);

            var row = UIKit.NewNode("Buttons", detail.transform);
            UIKit.HStack(row.gameObject, 8f, new RectOffset(0, 0, 0, 0), false);
            UIKit.Height(row, 46f);
            // 마지막 인자는 폭 비율. 숨긴 버튼은 레이아웃에서 빠지므로 start만 켜지면 전체 폭을 차지
            v.startButton = RowButton("StartButton", row, "시작", UIButtonStyle.Primary, 1f);
            v.continueButton = RowButton("ContinueButton", row, "이어하기 · 웨이브 3", UIButtonStyle.Primary, 2f);
            v.newGameButton = RowButton("NewGameButton", row, "새로 시작", UIButtonStyle.Normal, 1f);
            v.deleteButton = RowButton("DeleteSaveButton", row, "저장 삭제", UIButtonStyle.Normal, 1f);
            // 프리팹 기본 상태는 "세이브 없음" 기준
            v.continueButton.gameObject.SetActive(false);
            v.newGameButton.gameObject.SetActive(false);
            v.deleteButton.gameObject.SetActive(false);

            // 다른 UI 위에 떠야 하므로 마지막에 생성
            v.dialog = UIDialog.Build("ConfirmDialog", root, 460f);
            return v;
        }

        static Button RowButton(string name, Transform parent, string label, UIButtonStyle style, float weight)
        {
            var b = UIKit.NewButton(name, parent, label, style);
            UIKit.Flexible(b, weight);
            return b;
        }
    }
}