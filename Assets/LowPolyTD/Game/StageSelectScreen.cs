using System.Collections.Generic;
using UnityEngine;

namespace LowPolyTD.Game
{
    /// <summary>
    /// 스테이지 선택 화면. 카드 목록(잠금, 별, 최고 웨이브, 중간 저장), 선택한 맵의 3D 미리보기,
    /// 시작 / 이어하기 / 새로 시작 / 저장 삭제 처리.
    /// </summary>
    public class StageSelectScreen : MonoBehaviour
    {
        // TDProjectSetup이 씬 생성 시 연결. stages 배열 순서 = 표시 순서 = 해금 순서
        public TDAssets assets;
        public StageData[] stages;
        [Tooltip("The StageSelectUI prefab instance in this scene.")]
        public StageSelectView ui;

        Camera cam;
        StageMap map;
        Transform previewRoot;
        int selected;
        float time;
        // stages와 같은 인덱스. 세이브를 바꾼 뒤에는 Refresh()로 다시 읽어야 함
        RunSave[] runs;
        StageResult[] results;

        // 현재는 길이만 사용 (kind 범위 검사). 인덱스 = TowerSave.kind. 타워 추가 시 TowerPrefab()과 같이 수정
        static readonly string[] TowerKeys = { "cannon", "laser", "slow", "buff", "aa" };

        void Start()
        {
            Time.timeScale = 1f;
            // 연결이 빠져도 동작하도록 기본값으로 대체. 배열 안의 빈 항목(null)은 처리하지 않음
            if (stages == null || stages.Length == 0) stages = StageDefaults.Create();
            if (assets == null) assets = ScriptableObject.CreateInstance<TDAssets>();
            cam = TDUtil.SetupCamera(stages[0].skyColor);
            TDUtil.SetupLight();
            Refresh();

            // 초기 선택: 방금 플레이한 스테이지 → 없으면 아직 못 깬 첫 스테이지 → 전부 깼으면 마지막
            selected = -1;
            if (GameSession.Stage != null)
                for (int i = 0; i < stages.Length; i++)
                    if (stages[i].stageId == GameSession.Stage.stageId) selected = i;
            if (selected < 0)
            {
                selected = 0;
                for (int i = 0; i < stages.Length; i++)
                {
                    if (!Unlocked(i)) break;
                    selected = i;
                    if (results[i] == null || !results[i].cleared) break;
                }
            }
            BuildPreview();
            SetupUI();
        }

        void Refresh()
        {
            runs = new RunSave[stages.Length];
            results = new StageResult[stages.Length];
            for (int i = 0; i < stages.Length; i++)
            {
                runs[i] = SaveSystem.LoadRun(stages[i].stageId);
                results[i] = SaveSystem.GetResult(stages[i].stageId);
            }
        }

        // 배열상 바로 앞 스테이지 클리어가 조건. 중간에 스테이지를 끼워 넣으면 기존 유저의 해금 상태가 달라짐
        bool Unlocked(int i)
        {
            return i == 0 || (results[i - 1] != null && results[i - 1].cleared);
        }

        void Select(int i)
        {
            if (i < 0 || i >= stages.Length || i == selected) return;
            selected = i;
            BuildPreview();
            RefreshUI();
        }

        // 선택이 바뀔 때마다 맵 전체를 새로 생성
        void BuildPreview()
        {
            if (previewRoot != null) Destroy(previewRoot.gameObject);
            previewRoot = new GameObject("Preview").transform;
            var stage = stages[selected];
            map = new StageMap(stage);
            map.Build(assets, previewRoot);
            cam.backgroundColor = stage.skyColor;

            // 중간 저장에 있는 타워를 미리보기에 표시
            var run = runs[selected];
            if (run == null || run.towers == null) return;
            foreach (var t in run.towers)
            {
                var cell = new Vector2Int(t.x, t.y);
                // 저장 후 맵이 바뀌어 설치 불가가 된 칸이나 알 수 없는 kind는 건너뜀
                if (!map.IsBuildable(cell) || t.kind < 0 || t.kind >= TowerKeys.Length) continue;
                TDUtil.SpawnPrefab(TowerPrefab(t.kind), map.CellToWorld(cell, map.CellTop(cell)), Quaternion.Euler(0f, 180f, 0f), previewRoot, "Saved Tower");
            }
        }

        // 0~3 외에는 전부 대공 타워 반환. 범위 검사는 호출부에서 처리
        GameObject TowerPrefab(int kind)
        {
            switch (kind)
            {
                case 0: return assets.cannonTower;
                case 1: return assets.laserTower;
                case 2: return assets.slowTower;
                case 3: return assets.buffTower;
                default: return assets.antiAirTower;
            }
        }

        void LateUpdate()
        {
            time += Time.deltaTime;
            if (map != null)
                // pitch 52, fov 36, yaw는 ±10도로 천천히 흔들림. x -3.4는 맵을 화면 오른쪽으로 미는 값이라 UI 배치 변경 시 조정
                map.FitCamera(cam, 52f, 36f, Mathf.Sin(time * 0.25f) * 10f, new Vector3(-3.4f, 0f, 0.6f), 1.05f, 1.15f);
        }

        // resume이 false면 확인 없이 기존 세이브를 삭제. 세이브가 있으면 AskNewGame을 거칠 것
        void StartSelected(bool resume)
        {
            if (!resume) SaveSystem.DeleteRun(stages[selected].stageId);
            GameSession.Play(stages[selected], resume);
        }

        // ------------------------------------------------------------------ UI (StageSelectUI 프리팹)

        void SetupUI()
        {
            if (ui == null)
            {
                Debug.LogWarning("[LowPolyTD] StageSelectScreen.ui is empty, building a temporary UI. Run Tools > Low Poly TD > Build Scenes to get the editable prefab.");
                ui = StageSelectView.Build();
            }
            UIKit.EnsureEventSystem();
            UIKit.OnClick(ui.backButton, GameSession.GoTitle);
            UIKit.OnClick(ui.startButton, () => { if (Unlocked(selected)) StartSelected(false); });
            // 이어하기는 해금 검사 없음. 잠긴 스테이지에서는 버튼을 숨기는 것으로 처리 (RefreshUI)
            UIKit.OnClick(ui.continueButton, () => StartSelected(true));
            UIKit.OnClick(ui.newGameButton, AskNewGame);
            UIKit.OnClick(ui.deleteButton, AskDeleteSave);

            for (int i = 0; i < stages.Length; i++)
            {
                int index = i; // 클로저 캡처 때문에 복사본 필요
                var card = UIKit.EnsureItem(ui.cards, i);
                UIKit.OnClick(card.button, () => Select(index));
            }
            UIKit.ShowCount(ui.cards, stages.Length);
            ui.dialog.Hide();
            RefreshUI();
        }

        // 메모리의 runs/results로 화면만 갱신. 파일은 다시 읽지 않음
        void RefreshUI()
        {
            for (int i = 0; i < stages.Length; i++)
            {
                var s = stages[i];
                string status;
                if (!Unlocked(i)) status = "<color=#9aa6b2>잠김 · 이전 스테이지를 클리어하면 열려요</color>";
                else if (results[i] != null && results[i].cleared)
                    status = "<color=#ffd36b>" + TDGui.Stars(results[i].stars) + "</color>   최고 웨이브 " + results[i].bestWave + " / " + s.WaveCount;
                else if (results[i] != null)
                    status = "<color=#9aa6b2>☆☆☆</color>   최고 웨이브 " + results[i].bestWave + " / " + s.WaveCount;
                else status = "<color=#9aa6b2>☆☆☆   아직 도전하지 않음</color>";
                string save = runs[i] != null
                    ? "\n<color=#8fd3ff>저장됨 · 웨이브 " + runs[i].wave + " 준비 (" + runs[i].savedAt + ")</color>"
                    : "";
                var card = ui.cards[i];
                UIKit.SetStyle(card.button, i == selected ? UIButtonStyle.CardSelected : UIButtonStyle.Card);
                card.label.text = "<size=17><b>" + s.displayName + "</b></size>\n" + status + save;
            }

            var st = stages[selected];
            var run = runs[selected];
            bool unlocked = Unlocked(selected);
            ui.stageName.text = st.displayName;
            ui.description.text = st.description;
            ui.stats.text = "웨이브 " + st.WaveCount + "  ·  시작 골드 " + st.startGold + "  ·  요새 체력 " + st.startLives;
            var names = new List<string>();
            foreach (var e in st.EnemyTypes()) names.Add(StageData.EnemyName(e));
            ui.enemies.text = "등장: " + string.Join(", ", names.ToArray());

            // 깨진 세이브는 null로 로드되어 "시작"으로 표시되고, 누르면 해당 파일이 삭제됨
            bool hasRun = unlocked && run != null;
            ui.startButton.gameObject.SetActive(!hasRun);
            ui.continueButton.gameObject.SetActive(hasRun);
            ui.newGameButton.gameObject.SetActive(hasRun);
            ui.deleteButton.gameObject.SetActive(hasRun);
            if (hasRun) UIKit.SetText(ui.continueButton, "이어하기 · 웨이브 " + run.wave);
            else UIKit.Configure(ui.startButton, unlocked ? "시작" : "잠김", unlocked ? UIButtonStyle.Primary : UIButtonStyle.Normal, unlocked);
        }

        void AskNewGame()
        {
            var run = runs[selected];
            ui.dialog.Show("새로 시작하면 저장된 진행(웨이브 " + (run != null ? run.wave : 1) + ")이 지워져요.\n처음부터 시작할까요?",
                "새로 시작", () => StartSelected(false));
        }

        void AskDeleteSave()
        {
            var st = stages[selected];
            ui.dialog.Show(st.displayName + "의 중간 저장을 지울까요?\n클리어 기록과 별은 그대로 남아요.", "지우기", () =>
            {
                SaveSystem.DeleteRun(st.stageId);
                Refresh();
                BuildPreview();
                RefreshUI();
            });
        }

        // 구 Input Manager 사용. Active Input Handling이 Input System 단독이면 예외 발생
        void Update()
        {
            if (ui == null) return;
            // 대화상자가 열려 있으면 ESC(취소)만 받음
            if (ui.dialog.IsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) ui.dialog.Cancel();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape)) GameSession.GoTitle();
            else if (Input.GetKeyDown(KeyCode.UpArrow)) Select(selected - 1);
            else if (Input.GetKeyDown(KeyCode.DownArrow)) Select(selected + 1);
            else if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && Unlocked(selected))
                // 세이브가 있으면 이어하기, 없으면 새로 시작
                StartSelected(runs[selected] != null);
        }
    }
}