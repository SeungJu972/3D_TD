using System.Collections.Generic;
using UnityEngine;

namespace LowPolyTD.Game
{
    /// <summary>타이틀 화면. 첫 스테이지 맵을 배경으로 장식용 타워와 적을 배치하고, 이어하기 / 스테이지 선택 / 기록 초기화 / 종료 처리.</summary>
    public class TitleScreen : MonoBehaviour
    {
        // TDProjectSetup이 씬 생성 시 연결
        public TDAssets assets;

        public StageData[] stages;

        [Tooltip("The TitleUI prefab instance in this scene.")]
        public TitleView ui;

        // 배경에서 경로를 도는 장식용 적. 게임 로직(TDGame.Enemy)과 무관
        class Walker
        {
            public Transform tr;
            public float distance;
            public float speed;
            // 경로 높이(PathTop) 기준 추가 높이
            public float height;
        }

        readonly List<Walker> walkers = new List<Walker>();

        Camera cam;
        StageMap map;

        float yaw;

        StageData continueStage;
        RunSave continueRun;

        void Start()
        {
            Time.timeScale = 1f;

            // 연결이 빠져도 동작하도록 기본값으로 대체
            if (stages == null || stages.Length == 0)
                stages = StageDefaults.Create();

            if (assets == null)
                assets = ScriptableObject.CreateInstance<TDAssets>();

            // 배경은 항상 첫 스테이지
            var stage = stages[0];

            cam = TDUtil.SetupCamera(stage.skyColor);

            TDUtil.SetupLight();

            map = new StageMap(stage);

            var root = map.Build(assets, null);

            Decorate(root);

            RefreshContinue();

            SetupUI();
        }

        // 타워 좌표는 stage1 맵에 맞춘 하드코딩. stages[0]의 맵을 바꾸면 같이 수정 (설치 불가 칸은 로그 없이 생략됨)
        void Decorate(Transform root)
        {
            PlaceTower(assets.cannonTower, new Vector2Int(2, 3), root);
            PlaceTower(assets.laserTower, new Vector2Int(6, 3), root);
            PlaceTower(assets.slowTower, new Vector2Int(5, 3), root);
            PlaceTower(assets.buffTower, new Vector2Int(2, 4), root);
            PlaceTower(assets.antiAirTower, new Vector2Int(10, 4), root);

            // 인자: 프리팹, 시작 거리, 속도, 높이. 게임 내 속도(TDGame.enemyDefs)와는 별개 값
            AddWalker(assets.slime, 0.0f, 0.75f, 0f, root);
            AddWalker(assets.slime, 1.2f, 0.75f, 0f, root);
            AddWalker(assets.shieldBearer, 4.0f, 0.6f, 0f, root);
            AddWalker(assets.golem, 7.5f, 0.45f, 0f, root);
            AddWalker(assets.slime, 10.0f, 0.75f, 0f, root);

            AddWalker(
                assets.bat,
                13.0f,
                0.9f,
                // PointAt()이 PathTop 높이를 반환하므로 그만큼 뺌. 인게임과 달리 박쥐도 지상 경로를 따라감
                StageMap.FlyHeight - StageMap.PathTop,
                root
            );
        }

        void PlaceTower(GameObject prefab, Vector2Int cell, Transform root)
        {
            if (!map.IsBuildable(cell)) return;

            TDUtil.SpawnPrefab(
                prefab,
                map.CellToWorld(cell, map.CellTop(cell)),
                Quaternion.Euler(0f, 180f, 0f),
                root,
                "Tower"
            );
        }

        void AddWalker(
            GameObject prefab,
            float distance,
            float speed,
            float height,
            Transform root)
        {
            var go = TDUtil.SpawnPrefab(
                prefab,
                map.SpawnPos,
                Quaternion.identity,
                root,
                "Walker"
            );

            walkers.Add(new Walker
            {
                tr = go.transform,
                distance = distance,
                speed = speed,
                height = height
            });
        }

        // 이어하기 대상: 마지막 플레이 스테이지 → 없으면 세이브가 있는 첫 스테이지
        // 대상 세이브가 깨져 있으면 다른 세이브를 찾지 않고 이어하기 버튼을 숨김
        void RefreshContinue()
        {
            continueStage = null;
            continueRun = null;

            string last = SaveSystem.Progress.lastStageId;

            foreach (var s in stages)
            {
                if (s.stageId != last || !SaveSystem.HasRun(s.stageId))
                    continue;

                continueStage = s;
            }

            if (continueStage == null)
            {
                foreach (var s in stages)
                {
                    if (SaveSystem.HasRun(s.stageId))
                    {
                        continueStage = s;
                        break;
                    }
                }
            }

            if (continueStage != null)
                continueRun = SaveSystem.LoadRun(continueStage.stageId);

            if (continueRun == null)
                continueStage = null;
        }

        void Update()
        {
            HandleKeys();

            foreach (var w in walkers)
            {
                w.distance += w.speed * Time.deltaTime;

                Vector3 dir;

                // 끝에 도달하면 시작점으로 순환
                Vector3 p = map.PointAt(w.distance, out dir);

                w.tr.position = p + Vector3.up * w.height;

                if (dir.sqrMagnitude > 0.001f)
                {
                    w.tr.rotation = Quaternion.LookRotation(
                        new Vector3(dir.x, 0f, dir.z)
                    );
                }
            }
        }

        void LateUpdate()
        {
            // 좌우 ±25도, 한 번 왕복에 72초
            yaw += Time.deltaTime * 5f;

            if (map != null)
            {
                // 인자 순서: pitch 38, fov 34, yaw, 초점 오프셋, uiPad, zoom
                map.FitCamera(
                    cam,
                    38f,
                    34f,
                    Mathf.Sin(yaw * Mathf.Deg2Rad) * 25f,
                    new Vector3(0f, 0f, -1.2f),
                    1f,
                    0.95f
                );
            }
        }

        void SetupUI()
        {
            if (ui == null)
            {
                Debug.LogWarning(
                    "[LowPolyTD] TitleScreen.ui is empty, building a temporary UI. Run Tools > Low Poly TD > Build Scenes to get the editable prefab."
                );

                ui = TitleView.Build();
            }

            UIKit.EnsureEventSystem();

            UIKit.OnClick(ui.continueButton, Continue);
            UIKit.OnClick(ui.selectButton, GameSession.GoSelect);
            UIKit.OnClick(ui.resetButton, AskReset);
            UIKit.OnClick(ui.quitButton, TDUtil.Quit);

            ui.dialog.Hide();
            ui.toast.Hide();

            RefreshUI();
        }

        // 메모리의 continueRun 기준. 세이브를 바꿨으면 RefreshContinue()부터 호출
        void RefreshUI()
        {
            bool hasRun = continueRun != null;

            ui.continueButton.gameObject.SetActive(hasRun);

            if (hasRun)
            {
                UIKit.SetText(
                    ui.continueButton,
                    "이어하기   <size=13>" +
                    continueStage.displayName +
                    " · 웨이브 " +
                    continueRun.wave +
                    "</size>"
                );
            }

            UIKit.SetStyle(
                ui.selectButton,
                hasRun ? UIButtonStyle.Normal : UIButtonStyle.Primary
            );

            int cleared = 0;
            int stars = 0;

            foreach (var s in stages)
            {
                var r = SaveSystem.GetResult(s.stageId);

                if (r != null && r.cleared)
                {
                    cleared++;
                    stars += r.stars;
                }
            }

            // 스테이지당 별 3개 기준
            ui.summary.text =
                "클리어 " + cleared +
                " / " + stages.Length +
                "    <color=#ffd36b>★ " +
                stars +
                " / " + stages.Length * 3 +
                "</color>";
        }

        // 버튼은 세이브가 있을 때만 보이지만, Enter 키는 세이브 없이도 들어오므로 분기 필요
        void Continue()
        {
            if (continueRun != null)
                GameSession.Play(continueStage, true);
            else
                GameSession.GoSelect();
        }

        void AskReset()
        {
            ui.dialog.Show(
                "모든 스테이지의 기록(클리어, 별)과\n중간 저장 데이터를 지울까요?",
                "지우기",
                () =>
                {
                    // GameSession.Stage는 남아 있어, 직후 스테이지 선택에 들어가면 잠긴 스테이지가 선택돼 있을 수 있음
                    SaveSystem.ResetAll();

                    RefreshContinue();

                    RefreshUI();

                    ui.toast.Show("기록을 모두 지웠어요", 2f);
                }
            );
        }

        // 구 Input Manager 사용
        void HandleKeys()
        {
            if (ui == null) return;

            if (ui.dialog.IsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                    ui.dialog.Cancel();

                return;
            }

            if (
                Input.GetKeyDown(KeyCode.Return) ||
                Input.GetKeyDown(KeyCode.KeypadEnter)
            )
                Continue();
            else if (Input.GetKeyDown(KeyCode.Escape))
                // 확인창 없이 바로 종료
                TDUtil.Quit();
        }
    }
}