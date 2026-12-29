using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LowPolyTD.Game
{
    /// <summary>
    /// 인게임 화면(GameHUD 프리팹)의 UI 참조 모음: 상단 바, 타워 상점, 토스트, 체력바,
    /// 일시정지 메뉴, 재시작 확인창, 결과 패널. 로직은 없고 TDGame이 문구 갱신과 버튼 연결을 담당.
    /// 자식 순서 = 그리는 순서. 체력바가 맨 뒤, 팝업이 맨 앞.
    /// </summary>
    // 필드명을 바꾸면 프리팹의 참조 연결이 끊김. 변경 시 FormerlySerializedAs 사용
    public class GameHUDView : MonoBehaviour
    {
        [Header("Top bar")]
        // TMP가 아니라 레거시 uGUI Text 사용
        public Text stageName;
        public Text phase;
        public Text wave;
        public Text gold;
        public Text lives;
        public Button speedButton;
        public Button pauseButton;
        public Button waveButton;

        [Header("Tower shop")]
        // TDGame이 갱신하지 않는 고정 문구
        public Text hint;
        // 인덱스 = TDGame.towerDefs 순서
        public List<UICard> towerCards = new List<UICard>();

        [Header("Enemy health bars")]
        [Tooltip("Copied once per visible enemy. Its child 'Fill' is resized to the HP ratio.")]
        public RectTransform healthLayer;
        public RectTransform healthBarTemplate;

        [Header("Pause menu")]
        public GameObject pauseMenu;
        public Text pauseNote;
        public Button resumeButton;
        public Button saveToSelectButton;
        public Button saveToTitleButton;
        public Button restartButton;
        public Button leaveButton;
        public UIDialog restartDialog;

        [Header("Result panel")]
        public GameObject resultPanel;
        public Text resultTitle;
        public Text resultStars;
        public Text resultStats;
        // 승리 시 다음 스테이지, 패배 시 마지막 저장에서 이어하기. 해당 없으면 TDGame이 숨김
        public Button resultPrimaryButton;
        public Text resultNote;
        public Button resultRetryButton;
        public Button resultSelectButton;

        [Header("Popups")]
        public UIToast toast;

        // 프리팹 최초 생성용 (TDProjectSetup). 씬에 UI 연결이 없을 때는 TDGame이 임시 HUD로도 사용
        // 프리팹이 이미 있으면 여기를 고쳐도 반영 안 됨. 프리팹을 직접 수정하거나 Rebuild UI Prefabs 실행 (직접 고친 내용은 사라짐)
        // 아래 문구와 수치는 대부분 미리보기용이고 실행 시 TDGame이 덮어씀. 안내 문구(hint)는 예외
        public static GameHUDView Build()
        {
            var canvas = UIKit.NewCanvas("GameHUD");
            var root = canvas.transform;
            var v = canvas.gameObject.AddComponent<GameHUDView>();

            // ---- 체력바 (맨 뒤)
            v.healthLayer = UIKit.NewNode("HealthBars", root);
            UIKit.Stretch(v.healthLayer);
            var bar = UIKit.NewPanel("HealthBar", v.healthLayer, new Color(0.1f, 0.1f, 0.1f, 0.8f), false);
            UIKit.Anchor(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 6f));
            // TDGame이 "Fill" 이름으로 찾으므로 변경 금지. 최대 폭은 템플릿 폭 - 2로 계산함 (36 - 2 = 34)
            var fill = UIKit.NewPanel("Fill", bar.transform, new Color(0.36f, 0.82f, 0.42f), false);
            UIKit.Anchor(fill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(1f, 0f), new Vector2(34f, 4f));
            v.healthBarTemplate = bar.rectTransform;
            bar.gameObject.SetActive(false);

            // ---- 상단 바
            var top = UIKit.NewPanel("TopBar", root, UIKit.PanelColor);
            var trt = top.rectTransform;
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.offsetMin = new Vector2(10f, -56f);
            trt.offsetMax = new Vector2(-10f, -10f);
            UIKit.HStack(top.gameObject, 10f, new RectOffset(12, 12, 6, 6), false);

            v.stageName = HudText("StageName", top.transform, "<b>초원 입구</b>", 150f);
            v.phase = HudText("Phase", top.transform, "<color=#9be27a>준비 단계</color>", 90f);
            v.wave = HudText("Wave", top.transform, "웨이브 <b>1 / 6</b>", 120f);
            v.gold = HudText("Gold", top.transform, "골드 <b><color=#ffd36b>300</color></b>", 100f);
            v.lives = HudText("Lives", top.transform, "요새 <b>20 / 20</b>", 110f);
            var space = UIKit.NewNode("Space", top.transform);
            UIKit.Flexible(space, 1f);
            v.speedButton = BarButton("SpeedButton", top.transform, "1배속", UIButtonStyle.Normal, 76f);
            v.pauseButton = BarButton("PauseButton", top.transform, "일시정지", UIButtonStyle.Normal, 96f);
            v.waveButton = BarButton("WaveButton", top.transform, "웨이브 시작", UIButtonStyle.Primary, 140f);

            // ---- 타워 상점
            // 환불 70%, 고지대 +20%, 단축키 1~5는 TDGame 값과 수동으로 맞춰야 함. 기존 프리팹의 문구도 같이 수정
            v.hint = UIKit.NewLabel("Hint", root,
                "빈 땅 클릭: 설치  ·  설치한 타워 클릭: 70% 판매  ·  진한 풀(고지대): 사거리 +20%  ·  1~5: 선택  ·  Space: 웨이브  ·  Esc: 일시정지",
                13, TextAnchor.MiddleLeft, new Color(0.12f, 0.16f, 0.2f));
            var hrt = v.hint.rectTransform;
            hrt.anchorMin = new Vector2(0f, 0f);
            hrt.anchorMax = new Vector2(1f, 0f);
            hrt.pivot = new Vector2(0.5f, 0f);
            hrt.offsetMin = new Vector2(14f, 84f);
            hrt.offsetMax = new Vector2(-14f, 106f);

            var shop = UIKit.NewPanel("Shop", root, UIKit.PanelColor);
            var srt = shop.rectTransform;
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 0f);
            srt.pivot = new Vector2(0.5f, 0f);
            srt.offsetMin = new Vector2(10f, 10f);
            srt.offsetMax = new Vector2(-10f, 82f);
            UIKit.HStack(shop.gameObject, 8f, new RectOffset(8, 8, 8, 8), true);
            // 에디터 미리보기용. 실제 이름, 가격, 설명은 TDGame.towerDefs에서 채움
            string[] names = { "캐논", "레이저", "슬로우", "버프", "대공" };
            int[] costs = { 100, 150, 120, 200, 130 };
            for (int i = 0; i < names.Length; i++)
            {
                string text = "<b>" + (i + 1) + ". " + names[i] + "</b>  <color=#ffd36b>" + costs[i] + "G</color>\n<size=12>타워 설명</size>";
                var card = UIKit.NewCard("TowerCard " + (i + 1), shop.transform, text, 14, 56f);
                UIKit.Flexible(card, 1f);
                if (i == 0) UIKit.SetStyle(card.button, UIButtonStyle.CardSelected);
                v.towerCards.Add(card);
            }

            v.toast = UIToast.Build(root, 66f);

            // ---- 일시정지 메뉴
            GameObject pauseRoot;
            var pause = UIKit.NewModal("PauseMenu", root, 420f, out pauseRoot);
            v.pauseMenu = pauseRoot;
            Heading("Title", pause, "일시정지", 24, 32f);
            v.pauseNote = UIKit.NewLabel("Note", pause, "저장하면 지금 상태(웨이브 1 준비)로 기록돼요.", 13, TextAnchor.MiddleCenter, UIKit.SmallTextColor);
            UIKit.Height(v.pauseNote, 40f);
            v.resumeButton = MenuButton("ResumeButton", pause, "계속하기", UIButtonStyle.Primary);
            v.saveToSelectButton = MenuButton("SaveToSelectButton", pause, "저장하고 스테이지 선택으로", UIButtonStyle.Normal);
            v.saveToTitleButton = MenuButton("SaveToTitleButton", pause, "저장하고 타이틀로", UIButtonStyle.Normal);
            v.restartButton = MenuButton("RestartButton", pause, "처음부터 다시", UIButtonStyle.Normal);
            v.leaveButton = MenuButton("LeaveButton", pause, "저장하지 않고 나가기", UIButtonStyle.Normal);
            pauseRoot.SetActive(false);

            // ---- 결과 패널
            GameObject resultRoot;
            var result = UIKit.NewModal("ResultPanel", root, 480f, out resultRoot);
            v.resultPanel = resultRoot;
            v.resultTitle = Heading("Title", result, "스테이지 클리어!", 24, 34f);
            v.resultStars = UIKit.NewLabel("Stars", result, "★★☆", 40, TextAnchor.MiddleCenter, UIKit.GoldColor);
            UIKit.Height(v.resultStars, 46f);
            v.resultStats = UIKit.NewLabel("Stats", result, "웨이브 6 / 6   ·   남은 체력 18 / 20   ·   처치 52   ·   04:12", 13, TextAnchor.MiddleCenter, UIKit.SmallTextColor);
            UIKit.Height(v.resultStats, 30f);
            v.resultPrimaryButton = MenuButton("PrimaryButton", result, "다음 스테이지 · 바위 협곡", UIButtonStyle.Primary);
            v.resultNote = UIKit.NewLabel("AllClear", result, "<color=#ffd36b>모든 스테이지를 클리어했어요!</color>", 16, TextAnchor.MiddleCenter, UIKit.TextColor);
            UIKit.Height(v.resultNote, 44f);
            v.resultNote.gameObject.SetActive(false);
            v.resultRetryButton = MenuButton("RetryButton", result, "다시 하기", UIButtonStyle.Normal);
            v.resultSelectButton = MenuButton("StageSelectButton", result, "스테이지 선택", UIButtonStyle.Normal);
            resultRoot.SetActive(false);

            // 일시정지 메뉴 위에 떠야 하므로 마지막에 생성
            v.restartDialog = UIDialog.Build("RestartDialog", root, 440f);
            return v;
        }

        // 폭을 넘는 글자는 잘리지 않고 옆으로 넘침. 스테이지 이름이 길면 옆 항목과 겹칠 수 있음
        static Text HudText(string name, Transform parent, string text, float width)
        {
            var t = UIKit.NewLabel(name, parent, text, 16, TextAnchor.MiddleLeft, UIKit.TextColor);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Width(t, width);
            return t;
        }

        static Button BarButton(string name, Transform parent, string label, UIButtonStyle style, float width)
        {
            var b = UIKit.NewButton(name, parent, label, style);
            UIKit.Width(b, width);
            return b;
        }

        static Button MenuButton(string name, Transform parent, string label, UIButtonStyle style)
        {
            var b = UIKit.NewButton(name, parent, label, style);
            UIKit.Height(b, 44f);
            return b;
        }

        static Text Heading(string name, Transform parent, string text, int size, float height)
        {
            var t = UIKit.NewLabel(name, parent, text, size, TextAnchor.MiddleCenter, UIKit.TextColor, FontStyle.Bold);
            UIKit.Height(t, height);
            return t;
        }
    }
}