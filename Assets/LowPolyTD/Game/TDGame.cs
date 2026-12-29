using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LowPolyTD.Game
{
    /// <summary>
    /// 인게임 화면. GameSession.Stage를 플레이하고, Game 씬을 직접 실행하면 첫 스테이지로 시작.
    /// 타워 설치/판매는 웨이브 사이에만 가능. 웨이브 클리어마다 자동 저장.
    /// ESC: 일시정지 메뉴 (저장 후 나가기, 재시작, 저장 없이 나가기).
    /// </summary>
    public class TDGame : MonoBehaviour
    {
        public TDAssets assets;
        public StageData[] stages;
        [Tooltip("The GameHUD prefab instance in this scene.")]
        public GameHUDView ui;

        [Header("Camera")]
        [Tooltip("90 = straight down. 60 = slightly tilted top view.")]
        [Range(40f, 90f)] public float cameraPitch = 60f;
        [Range(20f, 60f)] public float cameraFov = 38f;

        enum State { Build, Wave, Win, Lose }
        // 값이 세이브(TowerSave.kind)와 towerDefs 인덱스로 그대로 쓰임. 순서 변경 금지, 추가는 맨 뒤에
        enum TowerKind { Cannon = 0, Laser = 1, Slow = 2, Buff = 3, AntiAir = 4 }

        class TowerDef
        {
            public TowerKind kind;
            public string name, desc;
            public int cost;
            // rate = 공격 간격(초), 낮을수록 빠름. dmg는 레이저는 초당, 대공은 미사일 1발 기준 (한 번에 2발)
            public float range, rate, dmg;
            public bool ground, air;
            public GameObject prefab;
        }

        class EnemyDef
        {
            public string name;
            // slowResist = 감속 저항 비율, frontArmor = 정면 피해 감소율, barHeight = 체력바 높이 (조준 높이에도 사용)
            public float hp, speed, slowResist, frontArmor, barHeight;
            // leak = 요새 도달 시 깎이는 체력
            public int reward, leak;
            public bool air;
            public GameObject prefab;
        }

        class Tower
        {
            public TowerDef def;
            public GameObject go;
            public Vector2Int cell;
            public Vector3 pos;
            // range는 고지대 보정이 적용된 값. buff는 RecalcBuffs()에서만 갱신
            public float range, cd, laserTime, buff = 1f;
            public Enemy target;
            public TowerTurret turret;
            public Transform muzzle;
            public Transform beam;
        }

        class Enemy
        {
            public EnemyDef def;
            public GameObject go;
            public Vector3 pos;
            public Vector3 forward = Vector3.right;
            // wp = 다음 목표 꺾임점 인덱스, remain = 요새까지 남은 거리 (타겟 우선순위 기준)
            public int wp;
            public float traveled, remain, hp, maxHp, slowTime;
            public bool dead;
        }

        class Shot
        {
            public bool missile;
            public GameObject go;
            // a, b, dur = 포탄용 (시작, 착탄 지점, 비행 시간) / vel, target, owner = 미사일용
            public Vector3 a, b, vel;
            public float t, dur, dmg;
            public Enemy target;
            public Tower owner;
        }

        class Fx
        {
            public LineRenderer lr;
            public Vector3 center;
            public float t, life, radius;
        }

        class SpawnEntry
        {
            public float time;
            public string type;
        }

        readonly Dictionary<Vector2Int, Tower> occupied = new Dictionary<Vector2Int, Tower>();
        readonly List<Tower> towers = new List<Tower>();
        readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<Shot> shots = new List<Shot>();
        readonly List<Fx> effects = new List<Fx>();
        readonly List<SpawnEntry> spawnQueue = new List<SpawnEntry>();

        StageData stage;
        StageMap map;
        TowerDef[] towerDefs;
        Dictionary<string, EnemyDef> enemyDefs;

        State state;
        bool paused;
        int gold, lives, wave, kills, speed = 1, selected, resultStars;
        float spawnClock, playTime;
        RunSave waveSnapshot; // 현재 웨이브 시작 직전 상태
        RunSave lastSave;     // 패배 화면의 이어하기용

        Camera cam;
        Transform worldRoot, dynamicRoot;
        LineRenderer hoverSquare, rangeRing;
        Vector2 mouseGui; // 좌상단 원점. StageMap.TryPickCell 입력용
        bool mouseValid, mouseOverUi;

        // 이전 표시값과 다를 때만 HUD 문자열 갱신 (매 프레임 GC 방지). HUD 항목 추가 시 비교 대상에도 추가할 것
        bool hudDirty = true;
        int shownGold = -1, shownLives = -1, shownWave = -1, shownSpeed = -1, shownSelected = -1, shownRemain = -1;
        State shownState;

        class HealthBar
        {
            public RectTransform root, fill;
            public Image fillImage;
        }
        readonly List<HealthBar> healthBars = new List<HealthBar>();
        static readonly Color HpColor = new Color(0.36f, 0.82f, 0.42f);
        static readonly Color SlowedHpColor = new Color(0.5f, 0.83f, 1f);

        // ------------------------------------------------------------------ 초기화

        void Awake()
        {
            Time.timeScale = 1f;
            if (assets == null) assets = ScriptableObject.CreateInstance<TDAssets>();
            if (stages == null || stages.Length == 0) stages = StageDefaults.Create();
            stage = GameSession.Stage != null ? GameSession.Stage : stages[0];
            // Resume은 한 번 읽고 바로 초기화
            bool resume = GameSession.Resume;
            GameSession.Stage = stage;
            GameSession.Resume = false;

            // 타워 밸런스 수치는 전부 여기. 에셋이 아니라 하드코딩. 배열 순서 = TowerKind 순서
            towerDefs = new[]
            {
                new TowerDef { kind = TowerKind.Cannon, name = "캐논", desc = "범위 피해 · 지상", cost = 100, range = 2.6f, rate = 1.0f, dmg = 34f, ground = true, prefab = assets.cannonTower },
                new TowerDef { kind = TowerKind.Laser, name = "레이저", desc = "지속 빔 · 점점 강해짐", cost = 150, range = 3.0f, dmg = 13f, ground = true, air = true, prefab = assets.laserTower },
                new TowerDef { kind = TowerKind.Slow, name = "슬로우", desc = "주변 적 40% 감속", cost = 120, range = 2.1f, rate = 1.2f, dmg = 5f, ground = true, air = true, prefab = assets.slowTower },
                new TowerDef { kind = TowerKind.Buff, name = "버프", desc = "주변 타워 공속 +25%", cost = 200, range = 1.6f, prefab = assets.buffTower },
                new TowerDef { kind = TowerKind.AntiAir, name = "대공", desc = "유도 미사일 · 공중", cost = 130, range = 3.6f, rate = 0.9f, dmg = 24f, air = true, prefab = assets.antiAirTower },
            };
            // 적 밸런스 수치. 키 = StageData.waves의 적 이름. hp는 1웨이브 기준이고 이후 hpGrowth 적용
            enemyDefs = new Dictionary<string, EnemyDef>
            {
                { "slime", new EnemyDef { name = "슬라임", hp = 55f, speed = 1.25f, reward = 6, leak = 1, barHeight = 0.65f, prefab = assets.slime } },
                { "golem", new EnemyDef { name = "골렘", hp = 280f, speed = 0.62f, reward = 22, leak = 3, slowResist = 0.5f, barHeight = 1.3f, prefab = assets.golem } },
                { "shield", new EnemyDef { name = "방패병", hp = 120f, speed = 0.95f, reward = 14, leak = 2, frontArmor = 0.5f, barHeight = 1.3f, prefab = assets.shieldBearer } },
                { "bat", new EnemyDef { name = "박쥐", hp = 38f, speed = 1.7f, reward = 5, leak = 1, air = true, barHeight = 0.4f, prefab = assets.bat } },
            };

            cam = TDUtil.SetupCamera(stage.skyColor);
            TDUtil.SetupLight();
            worldRoot = new GameObject("World").transform;
            dynamicRoot = new GameObject("Dynamic").transform;
            map = new StageMap(stage);
            map.Build(assets, worldRoot);
            hoverSquare = TDUtil.NewLine("Hover", worldRoot, assets.okMat, 0.05f, true);
            hoverSquare.positionCount = 4;
            rangeRing = TDUtil.NewLine("Range", worldRoot, assets.whiteMat, 0.035f, true);
            hoverSquare.enabled = false;
            rangeRing.enabled = false;

            SetupUI();
            NewRun();
            RunSave run = resume ? SaveSystem.LoadRun(stage.stageId) : null;
            if (run != null)
            {
                ApplyRun(run);
                ShowToast("저장한 곳부터 이어서 시작해요 · 웨이브 " + wave + " 준비");
            }
            else
            {
                ShowToast("빈 땅을 클릭해 타워를 짓고, Space 또는 [웨이브 시작]을 누르세요");
            }
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        // 같은 씬에서 상태만 초기화. Restart()는 이걸 쓰지 않고 씬을 다시 로드함
        void NewRun()
        {
            foreach (var t in towers)
            {
                if (t.go) Destroy(t.go);
                if (t.beam) Destroy(t.beam.gameObject);
            }
            foreach (var e in enemies) if (e.go) Destroy(e.go);
            foreach (var s in shots) if (s.go) Destroy(s.go);
            foreach (var f in effects) if (f.lr) Destroy(f.lr.gameObject);
            towers.Clear();
            enemies.Clear();
            shots.Clear();
            effects.Clear();
            occupied.Clear();
            spawnQueue.Clear();
            gold = stage.startGold;
            lives = stage.startLives;
            wave = 1;
            kills = 0;
            playTime = 0f;
            state = State.Build;
            paused = false;
            waveSnapshot = null;
            Time.timeScale = 1f;
            ui.pauseMenu.SetActive(false);
            ui.resultPanel.SetActive(false);
            ui.restartDialog.Hide();
            hudDirty = true;
        }

        // ------------------------------------------------------------------ 저장 / 불러오기

        // 적, 투사체는 저장하지 않으므로 준비 단계 상태에서만 호출할 것
        RunSave CaptureRun()
        {
            var run = new RunSave { stageId = stage.stageId, wave = wave, gold = gold, lives = lives, kills = kills, playTime = playTime };
            foreach (var t in towers)
                run.towers.Add(new TowerSave { kind = (int)t.def.kind, x = t.cell.x, y = t.cell.y });
            return run;
        }

        // 맵이 바뀌어 설치 불가가 된 타워는 환불 없이 제외됨
        void ApplyRun(RunSave run)
        {
            NewRun();
            wave = Mathf.Clamp(run.wave, 1, Mathf.Max(1, stage.WaveCount));
            gold = run.gold;
            lives = Mathf.Max(1, run.lives);
            kills = run.kills;
            playTime = run.playTime;
            if (run.towers != null)
            {
                foreach (var ts in run.towers)
                {
                    var cell = new Vector2Int(ts.x, ts.y);
                    if (ts.kind < 0 || ts.kind >= towerDefs.Length || !map.IsBuildable(cell) || occupied.ContainsKey(cell)) continue;
                    Place(cell, ts.kind, false);
                }
            }
            RecalcBuffs();
        }

        void SaveAndExit(bool toTitle)
        {
            // 전투 중이면 웨이브 시작 직전 상태로 저장
            RunSave run = state == State.Wave && waveSnapshot != null ? waveSnapshot : CaptureRun();
            SaveSystem.SaveRun(run);
            if (toTitle) GameSession.GoTitle();
            else GameSession.GoSelect();
        }

        // 확인 없이 중간 저장 삭제. 일시정지 메뉴는 확인창을 거치지만 결과 화면 버튼은 바로 호출함
        void Restart()
        {
            SaveSystem.DeleteRun(stage.stageId);
            GameSession.Play(stage, false);
        }

        int StageIndex()
        {
            for (int i = 0; i < stages.Length; i++)
                if (stages[i] != null && stages[i].stageId == stage.stageId) return i;
            return -1;
        }

        StageData NextStage()
        {
            int i = StageIndex();
            return i >= 0 && i + 1 < stages.Length ? stages[i + 1] : null;
        }

        // timeScale 복구 포함. 일시정지는 paused를 직접 바꾸지 말고 이 메서드로 처리
        void SetPaused(bool value)
        {
            if (state == State.Win || state == State.Lose) value = false;
            paused = value;
            ui.pauseMenu.SetActive(value);
            if (value) RefreshPauseMenu();
            else ui.restartDialog.Hide();
            Time.timeScale = value ? 0f : (state == State.Wave ? speed : 1f);
            if (value)
            {
                hoverSquare.enabled = false;
                rangeRing.enabled = false;
            }
        }

        // ------------------------------------------------------------------ 메인 루프

        void Update()
        {
            HandleInput();
            if (paused) return;
            // 이펙트와 플레이 시간은 배속 영향을 받지 않음
            UpdateEffects(Time.unscaledDeltaTime);
            if (map.portal != null) map.portal.widthMultiplier = 0.05f + 0.02f * Mathf.Sin(Time.unscaledTime * 3f);
            if (state == State.Build || state == State.Wave) playTime += Time.unscaledDeltaTime;
            if (state != State.Wave) return;

            // 처리 순서: 스폰 → 적 이동 → 타워 → 투사체 → 사망 적 제거 → 클리어 판정
            float dt = Time.deltaTime;
            spawnClock += dt;
            while (spawnQueue.Count > 0 && spawnQueue[0].time <= spawnClock)
            {
                SpawnEnemy(spawnQueue[0].type);
                spawnQueue.RemoveAt(0);
            }

            // 주의: 패배한 프레임에도 루프가 끝까지 돌아, 적이 동시에 더 도달하면 EndGame이 중복 호출될 수 있음 (plays 중복 증가)
            for (int i = 0; i < enemies.Count; i++)
                if (!enemies[i].dead) MoveEnemy(enemies[i], dt);
            if (state != State.Wave) return; // 이번 프레임에 패배

            for (int i = 0; i < towers.Count; i++) UpdateTower(towers[i], dt);
            UpdateShots(dt);
            enemies.RemoveAll(e => e.dead);

            if (spawnQueue.Count == 0 && enemies.Count == 0) WaveCleared();
        }

        void LateUpdate()
        {
            // 해상도 변경에 대응하려고 매 프레임 호출
            map.FitCamera(cam, cameraPitch, cameraFov, 0f, Vector3.zero, 1.25f, 1f);
            UpdateHover();
            RefreshHud();
            UpdateHealthBars();
        }

        void StartWave()
        {
            if (paused) return;
            if (state == State.Wave) { ShowToast("웨이브가 진행 중이에요."); return; }
            if (state != State.Build) return;
            waveSnapshot = CaptureRun();
            spawnQueue.Clear();
            float time = 0.3f;
            // enemyDefs에 없는 적 이름은 로그 없이 제외. 웨이브 전체가 제외되면 바로 클리어 처리됨
            foreach (var g in stage.ParseWave(wave - 1))
            {
                if (!enemyDefs.ContainsKey(g.enemy)) continue;
                for (int i = 0; i < g.count; i++)
                {
                    spawnQueue.Add(new SpawnEntry { time = time, type = g.enemy });
                    // 적별 스폰 간격(초). 하드코딩
                    time += g.enemy == "golem" ? 1.3f : g.enemy == "shield" ? 0.9f : 0.65f;
                }
            }
            spawnClock = 0f;
            state = State.Wave;
            Time.timeScale = speed;
        }

        void WaveCleared()
        {
            foreach (var s in shots) if (s.go) Destroy(s.go);
            shots.Clear();
            foreach (var t in towers)
            {
                t.target = null;
                if (t.turret != null) t.turret.target = null;
                if (t.beam) t.beam.gameObject.SetActive(false);
            }
            // 클리어 보너스
            int bonus = 50 + 10 * wave;
            gold += bonus;
            Time.timeScale = 1f;
            if (wave >= stage.WaveCount) { EndGame(true); return; }
            wave++;
            state = State.Build;
            // 자동 저장은 클리어 직후 1회뿐. 이후 준비 단계에서 지은 타워는 직접 저장하거나 다음 웨이브를 깨야 남음
            SaveSystem.SaveRun(CaptureRun());
            ShowToast("웨이브 클리어! 보너스 " + bonus + "G · 자동 저장됨");
        }

        void EndGame(bool win)
        {
            state = win ? State.Win : State.Lose;
            paused = false;
            ui.pauseMenu.SetActive(false);
            ui.restartDialog.Hide();
            Time.timeScale = 1f;
            foreach (var t in towers) if (t.beam) t.beam.gameObject.SetActive(false);

            resultStars = 0;
            if (win)
            {
                // 별: 남은 체력 90% 이상 3개, 50% 이상 2개, 그 외 1개
                float ratio = lives / (float)Mathf.Max(1, stage.startLives);
                resultStars = ratio >= 0.9f ? 3 : ratio >= 0.5f ? 2 : 1;
            }
            // 패배 시 bestWave에는 깬 웨이브가 아니라 도달한 웨이브를 기록
            SaveSystem.RecordResult(stage.stageId, win, resultStars, win ? stage.WaveCount : wave);
            if (win) SaveSystem.DeleteRun(stage.stageId);
            // 패배해도 중간 저장은 유지. 마지막 저장에서 이어하기 가능
            lastSave = win ? null : SaveSystem.LoadRun(stage.stageId);
            ShowResult();
        }

        // ------------------------------------------------------------------ 적

        void SpawnEnemy(string type)
        {
            var def = enemyDefs[type];
            Vector3 p = map.SpawnPos;
            if (def.air) p.y = StageMap.FlyHeight;
            var go = TDUtil.SpawnPrefab(def.prefab, p, Quaternion.LookRotation(Vector3.right), dynamicRoot, def.name);
            float hp = def.hp * Mathf.Pow(stage.hpGrowth, wave - 1);
            enemies.Add(new Enemy { def = def, go = go, pos = p, wp = 1, hp = hp, maxHp = hp, remain = map.pathLength });
        }

        void MoveEnemy(Enemy e, float dt)
        {
            // 기본 40% 감속, slowResist만큼 약해짐 (골렘 20%). 중첩 없음
            float slowFactor = e.slowTime > 0f ? 1f - 0.4f * (1f - e.def.slowResist) : 1f;
            e.slowTime -= dt;
            float step = e.def.speed * slowFactor * dt;
            Vector3[] path = map.pathWorld;

            if (e.def.air)
            {
                // 공중 유닛은 경로를 무시하고 요새까지 직선 비행
                Vector3 goal = new Vector3(map.FortressPos.x, StageMap.FlyHeight, map.FortressPos.z);
                Vector3 to = goal - e.pos;
                float d = to.magnitude;
                if (d <= step) { Leak(e); return; }
                e.pos += to / d * step;
                e.remain = d - step;
                Face(e, to);
            }
            else
            {
                // 한 프레임에 꺾임점을 여러 개 지나도 거리 손실이 없도록 반복 처리
                while (step > 0f && e.wp < path.Length)
                {
                    Vector3 to = path[e.wp] - e.pos;
                    float d = to.magnitude;
                    if (d <= step)
                    {
                        e.pos = path[e.wp];
                        e.wp++;
                        step -= d;
                        e.traveled += d;
                    }
                    else
                    {
                        e.pos += to / d * step;
                        e.traveled += step;
                        Face(e, to);
                        step = 0f;
                    }
                }
                if (e.wp >= path.Length) { Leak(e); return; }
                e.remain = map.pathLength - e.traveled;
            }
            e.go.transform.position = e.pos;
        }

        void Face(Enemy e, Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-6f) return;
            e.forward = dir.normalized;
            e.go.transform.rotation = Quaternion.LookRotation(e.forward);
        }

        // 요새 도달 처리. 처치 보상 없음
        void Leak(Enemy e)
        {
            e.dead = true;
            if (e.go) Destroy(e.go);
            lives = Mathf.Max(0, lives - e.def.leak);
            Ring(map.FortressPos + Vector3.up * 0.1f, 0.6f, assets.badMat);
            if (lives <= 0) EndGame(false);
        }

        // source = 피해가 온 위치 (정면 방어 판정용). 레이저/슬로우는 타워 위치, 캐논은 착탄 지점
        void Hurt(Enemy e, float dmg, Vector3 source)
        {
            if (e.dead) return;
            if (e.def.frontArmor > 0f)
            {
                Vector3 to = source - e.pos;
                to.y = 0f;
                if (to.sqrMagnitude > 1e-4f && Vector3.Dot(e.forward, to.normalized) > 0.3f)
                    dmg *= 1f - e.def.frontArmor; // 정면 약 ±72도 안에서 맞으면 감소
            }
            e.hp -= dmg;
            if (e.hp <= 0f)
            {
                e.dead = true;
                kills++;
                gold += e.def.reward;
                Ring(e.pos + Vector3.up * 0.1f, 0.35f, assets.whiteMat);
                if (e.go) Destroy(e.go);
            }
        }

        Vector3 AimPoint(Enemy e)
        {
            return e.pos + Vector3.up * (e.def.air ? 0f : e.def.barHeight * 0.45f);
        }

        // ------------------------------------------------------------------ 타워

        bool InRange(Tower t, Enemy e)
        {
            if (e.dead) return false;
            if (e.def.air ? !t.def.air : !t.def.ground) return false;
            float dx = e.pos.x - t.pos.x, dz = e.pos.z - t.pos.z;
            return dx * dx + dz * dz <= t.range * t.range;
        }

        // 요새에 가장 가까운 적 우선. 공중은 직선 거리, 지상은 남은 경로 길이라 레이저는 공중을 먼저 잡는 경향이 있음
        Enemy PickTarget(Tower t)
        {
            Enemy best = null;
            foreach (var e in enemies)
                if (InRange(t, e) && (best == null || e.remain < best.remain)) best = e;
            return best;
        }

        // 버프는 cd 감소 속도에 곱함. 레이저는 쿨다운이 없어 피해량에 곱함
        void UpdateTower(Tower t, float dt)
        {
            var d = t.def;
            if (d.kind == TowerKind.Buff) return;
            t.cd -= dt * t.buff;

            if (d.kind == TowerKind.Slow)
            {
                if (t.cd > 0f) return;
                bool any = false;
                foreach (var e in enemies)
                {
                    if (!InRange(t, e)) continue;
                    any = true;
                    // 지속 1.6초 > 발동 간격 1.2초. 범위 안에서는 감속이 끊기지 않음
                    e.slowTime = 1.6f;
                    Hurt(e, d.dmg, t.pos);
                }
                if (any)
                {
                    t.cd = d.rate;
                    Ring(t.pos + Vector3.up * 0.06f, t.range, assets.iceMat);
                }
                return;
            }

            // 한 번 잡은 타겟은 죽거나 사거리를 벗어날 때까지 유지
            if (t.target != null && !InRange(t, t.target)) t.target = null;
            if (t.target == null)
            {
                t.target = PickTarget(t);
                t.laserTime = 0f;
            }
            Enemy target = t.target;
            if (t.turret != null) t.turret.target = target != null ? target.go.transform : null;

            if (d.kind == TowerKind.Laser)
            {
                if (target != null)
                {
                    t.laserTime += dt;
                    UpdateBeam(t, target);
                    // 같은 타겟을 3초 유지하면 최대 2.8배. 타겟이 바뀌면 초기화
                    Hurt(target, d.dmg * t.buff * (1f + Mathf.Min(t.laserTime, 3f) * 0.6f) * dt, t.pos);
                }
                else if (t.beam)
                {
                    t.beam.gameObject.SetActive(false);
                }
                return;
            }

            if (target == null || t.cd > 0f) return;
            if (t.turret != null && t.turret.yawPart != null)
            {
                Vector3 facing = t.turret.yawPart.forward;
                facing.y = 0f;
                Vector3 to = target.pos - t.pos;
                to.y = 0f;
                if (Vector3.Angle(facing, to) > 20f) return; // 포탑이 20도 이내로 조준될 때까지 대기
            }

            t.cd = d.rate;
            Vector3 from = t.muzzle != null ? t.muzzle.position : t.pos + Vector3.up;
            if (d.kind == TowerKind.Cannon)
            {
                var ball = TDUtil.Prim(PrimitiveType.Sphere, dynamicRoot, from, Vector3.one * 0.14f, assets.stoneDarkMat);
                // 발사 시점의 적 위치로 날아감. 예측 사격이 아니라 빠른 적은 빗나갈 수 있음
                shots.Add(new Shot { go = ball.gameObject, a = from, b = target.pos, dur = 0.45f, dmg = d.dmg });
            }
            else
            {
                Vector3 right = t.turret != null && t.turret.yawPart != null ? t.turret.yawPart.right : Vector3.right;
                for (int s = -1; s <= 1; s += 2)
                {
                    var m = TDUtil.Prim(PrimitiveType.Capsule, dynamicRoot, from + right * (0.1f * s), new Vector3(0.06f, 0.08f, 0.06f), assets.badMat);
                    shots.Add(new Shot { missile = true, go = m.gameObject, vel = Vector3.up * 2.5f, dmg = d.dmg, target = target, owner = t });
                }
            }
        }

        void UpdateBeam(Tower t, Enemy e)
        {
            if (!t.beam) t.beam = TDUtil.Prim(PrimitiveType.Cylinder, dynamicRoot, Vector3.zero, Vector3.one, assets.crystalMat, false);
            t.beam.gameObject.SetActive(true);
            Vector3 a = t.muzzle != null ? t.muzzle.position : t.pos + Vector3.up;
            Vector3 dir = AimPoint(e) - a;
            float len = dir.magnitude;
            if (len < 1e-4f) return;
            float w = 0.05f + Mathf.Min(t.laserTime, 3f) * 0.025f;
            t.beam.position = a + dir * 0.5f;
            t.beam.rotation = Quaternion.FromToRotation(Vector3.up, dir);
            t.beam.localScale = new Vector3(w, len * 0.5f, w); // Unity 기본 실린더 높이가 2라서 0.5배
        }

        void UpdateShots(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                s.t += dt;
                bool done = false;

                if (!s.missile)
                {
                    float k = Mathf.Clamp01(s.t / s.dur);
                    Vector3 p = Vector3.Lerp(s.a, s.b, k);
                    p.y += Mathf.Sin(k * Mathf.PI) * 0.9f;
                    s.go.transform.position = p;
                    if (k >= 1f)
                    {
                        done = true;
                        foreach (var e in enemies)
                            // 폭발 반경 0.9 (0.81 = 0.9²). 거리별 피해 감소 없음. 아래 Ring 반경과 같이 수정
                            if (!e.def.air && !e.dead && (e.pos - s.b).sqrMagnitude < 0.81f) Hurt(e, s.dmg, s.b);
                        Ring(s.b + Vector3.up * 0.05f, 0.9f, assets.goldMat);
                    }
                }
                else
                {
                    // 타겟이 죽으면 발사한 타워의 사거리 안에서 재탐색. 없거나 3초가 지나면 소멸
                    if (s.target != null && s.target.dead) s.target = s.owner != null ? PickTarget(s.owner) : null;
                    if (s.target == null || s.t > 3f)
                    {
                        done = true;
                    }
                    else
                    {
                        Vector3 to = AimPoint(s.target) - s.go.transform.position;
                        float d = to.magnitude;
                        if (d < 0.25f)
                        {
                            Hurt(s.target, s.dmg, s.go.transform.position);
                            done = true;
                        }
                        else
                        {
                            s.vel = Vector3.Lerp(s.vel, to / d * 7f, Mathf.Min(1f, dt * 6f));
                            s.go.transform.position += s.vel * dt;
                            if (s.vel.sqrMagnitude > 1e-4f) s.go.transform.rotation = Quaternion.FromToRotation(Vector3.up, s.vel);
                        }
                    }
                }

                if (done)
                {
                    if (s.go) Destroy(s.go);
                    shots.RemoveAt(i);
                }
            }
        }

        // 설치 가능 여부와 골드는 검사하지 않음. 호출부에서 확인할 것
        void Place(Vector2Int cell, int kindIndex, bool pay)
        {
            var d = towerDefs[kindIndex];
            Vector3 pos = map.CellToWorld(cell, map.CellTop(cell));
            var go = TDUtil.SpawnPrefab(d.prefab, pos, Quaternion.Euler(0f, 180f, 0f), dynamicRoot, d.name);
            var t = new Tower
            {
                def = d,
                go = go,
                cell = cell,
                pos = pos,
                // 고지대 사거리 1.2배. UpdateHover()의 미리보기에도 같은 값이 있으니 같이 수정
                range = d.range * (map.highCells.Contains(cell) ? 1.2f : 1f),
                turret = go.GetComponent<TowerTurret>(),
                muzzle = TDUtil.FindDeep(go.transform, "FirePoint")
            };
            towers.Add(t);
            occupied[cell] = t;
            if (pay)
            {
                gold -= d.cost;
                Ring(pos + Vector3.up * 0.05f, 0.5f, assets.whiteMat);
            }
            RecalcBuffs();
        }

        void Sell(Tower t)
        {
            if (t.go) Destroy(t.go);
            if (t.beam) Destroy(t.beam.gameObject);
            towers.Remove(t);
            occupied.Remove(t.cell);
            // 환불 70%. HandleWorldClick()의 안내 문구에도 같은 값이 있으니 같이 수정
            gold += Mathf.RoundToInt(t.def.cost * 0.7f);
            RecalcBuffs();
        }

        // 설치/판매 시 재계산. 버프 타워가 여러 개 겹쳐도 25%까지만 적용
        void RecalcBuffs()
        {
            foreach (var t in towers)
            {
                t.buff = 1f;
                foreach (var b in towers)
                {
                    if (b == t || b.def.kind != TowerKind.Buff) continue;
                    float dx = b.pos.x - t.pos.x, dz = b.pos.z - t.pos.z;
                    if (dx * dx + dz * dz <= b.range * b.range) { t.buff = 1.25f; break; }
                }
            }
        }

        // ------------------------------------------------------------------ 마우스 오버 / 클릭

        void UpdateHover()
        {
            Vector2Int cell = default(Vector2Int);
            bool show = !paused && state == State.Build && mouseValid && !mouseOverUi && map.TryPickCell(cam, mouseGui, out cell);
            hoverSquare.enabled = show;
            rangeRing.enabled = false;
            if (!show) return;

            Vector3 c = map.CellToWorld(cell, map.CellTop(cell) + 0.02f);
            hoverSquare.SetPosition(0, c + new Vector3(-0.46f, 0f, -0.46f));
            hoverSquare.SetPosition(1, c + new Vector3(0.46f, 0f, -0.46f));
            hoverSquare.SetPosition(2, c + new Vector3(0.46f, 0f, 0.46f));
            hoverSquare.SetPosition(3, c + new Vector3(-0.46f, 0f, 0.46f));

            Tower existing;
            occupied.TryGetValue(cell, out existing);
            bool buildable = existing == null && map.IsBuildable(cell);
            bool affordable = gold >= towerDefs[selected].cost;
            hoverSquare.sharedMaterial = existing != null ? assets.whiteMat : (buildable && affordable) ? assets.okMat : assets.badMat;
            if (existing != null || buildable)
            {
                rangeRing.enabled = true;
                float r = existing != null ? existing.range : towerDefs[selected].range * (map.highCells.Contains(cell) ? 1.2f : 1f);
                TDUtil.SetCircle(rangeRing, c, r);
            }
        }

        void HandleWorldClick(Vector2 guiPos)
        {
            if (state == State.Win || state == State.Lose || paused) return;
            Vector2Int cell;
            if (!map.TryPickCell(cam, guiPos, out cell)) return;
            if (state != State.Build)
            {
                ShowToast("전투 중에는 설치할 수 없어요. 웨이브가 끝나면 다시 준비 단계예요.");
                return;
            }
            Tower t;
            // 기존 타워를 클릭하면 확인 없이 바로 판매됨
            if (occupied.TryGetValue(cell, out t))
            {
                int refund = Mathf.RoundToInt(t.def.cost * 0.7f);
                Sell(t);
                ShowToast(t.def.name + " 판매 · " + refund + "G 돌려받음");
                return;
            }
            if (!map.IsBuildable(cell)) { ShowToast("여기는 지을 수 없어요."); return; }
            if (gold < towerDefs[selected].cost) { ShowToast("골드가 부족해요."); return; }
            Place(cell, selected, true);
        }

        void ShowToast(string message)
        {
            if (ui != null && ui.toast != null) ui.toast.Show(message, 2.4f);
        }

        // ------------------------------------------------------------------ UI (GameHUD 프리팹)

        void SetupUI()
        {
            if (ui == null)
            {
                Debug.LogWarning("[LowPolyTD] TDGame.ui is empty, building a temporary HUD. Run Tools > Low Poly TD > Build Scenes to get the editable prefab.");
                ui = GameHUDView.Build();
            }
            UIKit.EnsureEventSystem();

            UIKit.OnClick(ui.speedButton, ToggleSpeed);
            UIKit.OnClick(ui.pauseButton, () => SetPaused(true));
            UIKit.OnClick(ui.waveButton, StartWave);

            for (int i = 0; i < towerDefs.Length; i++)
            {
                int index = i; // 클로저 캡처 때문에 복사본 필요
                var card = UIKit.EnsureItem(ui.towerCards, i);
                UIKit.OnClick(card.button, () => SelectTower(index));
            }
            UIKit.ShowCount(ui.towerCards, towerDefs.Length);

            UIKit.OnClick(ui.resumeButton, () => SetPaused(false));
            UIKit.OnClick(ui.saveToSelectButton, () => SaveAndExit(false));
            UIKit.OnClick(ui.saveToTitleButton, () => SaveAndExit(true));
            UIKit.OnClick(ui.restartButton, () =>
                ui.restartDialog.Show("이 스테이지의 진행과 중간 저장이 지워지고\n웨이브 1부터 다시 시작해요.", "처음부터", Restart));
            UIKit.OnClick(ui.leaveButton, GameSession.GoSelect);

            UIKit.OnClick(ui.resultPrimaryButton, () =>
            {
                if (state == State.Win)
                {
                    var next = NextStage();
                    // 다음 스테이지에 중간 저장이 있으면 이어하기로 진입
                    if (next != null) GameSession.Play(next, SaveSystem.HasRun(next.stageId));
                }
                else if (lastSave != null) GameSession.Play(stage, true);
            });
            UIKit.OnClick(ui.resultRetryButton, Restart);
            UIKit.OnClick(ui.resultSelectButton, GameSession.GoSelect);

            ui.toast.Hide();
            if (ui.healthBarTemplate != null) ui.healthBarTemplate.gameObject.SetActive(false);
        }

        void ToggleSpeed()
        {
            speed = speed == 1 ? 2 : 1;
            if (state == State.Wave && !paused) Time.timeScale = speed;
        }

        void SelectTower(int index)
        {
            if (index >= 0 && index < towerDefs.Length) selected = index;
        }

        /// <summary>단축키와 월드 클릭 처리. UI 버튼 클릭은 uGUI가 처리. 구 Input Manager 사용.</summary>
        void HandleInput()
        {
            bool ended = state == State.Win || state == State.Lose;
            bool modal = paused || ended;

            Vector3 mp = Input.mousePosition;
            mouseValid = mp.x >= 0f && mp.y >= 0f && mp.x <= Screen.width && mp.y <= Screen.height;
            mouseGui = new Vector2(mp.x, Screen.height - mp.y);
            mouseOverUi = modal || UIKit.PointerOverUI(); // UI 위에서는 월드 클릭 차단

            if (Input.GetKeyDown(KeyCode.Escape) && !ended)
            {
                if (ui.restartDialog.IsOpen) ui.restartDialog.Cancel(); // 일시정지 메뉴로 복귀
                else SetPaused(!paused);
                return;
            }
            if (modal) return;

            for (int i = 0; i < towerDefs.Length && i < 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) SelectTower(i);
            if (Input.GetKeyDown(KeyCode.Space)) StartWave();

            if (Input.GetMouseButtonDown(0) && mouseValid && !mouseOverUi) HandleWorldClick(mouseGui);
        }

        /// <summary>상단 바와 타워 카드 갱신. 표시값이 바뀌었을 때만 실행.</summary>
        void RefreshHud()
        {
            int remain = state == State.Wave ? spawnQueue.Count + enemies.Count : -1;
            if (!hudDirty && gold == shownGold && lives == shownLives && wave == shownWave && state == shownState
                && speed == shownSpeed && selected == shownSelected && remain == shownRemain) return;
            hudDirty = false;
            shownGold = gold;
            shownLives = lives;
            shownWave = wave;
            shownState = state;
            shownSpeed = speed;
            shownSelected = selected;
            shownRemain = remain;

            ui.stageName.text = "<b>" + stage.displayName + "</b>";
            ui.phase.text = state == State.Build ? "<color=#9be27a>준비 단계</color>"
                : state == State.Wave ? "<color=#ff8a80>전투 중</color>"
                : state == State.Win ? "<color=#8fd3ff>클리어</color>" : "<color=#ff8a80>패배</color>";
            ui.wave.text = "웨이브 <b>" + wave + " / " + stage.WaveCount + "</b>";
            ui.gold.text = "골드 <b><color=#ffd36b>" + gold + "</color></b>";
            ui.lives.text = "요새 <b>" + lives + " / " + stage.startLives + "</b>";
            UIKit.SetText(ui.speedButton, speed + "배속");
            UIKit.Configure(ui.waveButton, state == State.Wave ? "남은 적 " + remain : "웨이브 시작",
                state == State.Build ? UIButtonStyle.Primary : UIButtonStyle.Normal);

            for (int i = 0; i < towerDefs.Length && i < ui.towerCards.Count; i++)
            {
                var d = towerDefs[i];
                var card = ui.towerCards[i];
                UIKit.SetStyle(card.button, i == selected ? UIButtonStyle.CardSelected : UIButtonStyle.Card);
                card.label.text = "<b>" + (i + 1) + ". " + d.name + "</b>  <color=#ffd36b>" + d.cost + "G</color>\n<size=12>" + d.desc + "</size>";
                if (gold < d.cost) card.label.color = new Color(1f, 1f, 1f, 0.45f); // 골드 부족 시 흐리게
            }
        }

        void RefreshPauseMenu()
        {
            ui.pauseNote.text = state == State.Wave
                ? "저장하면 이번 웨이브 시작 직전(웨이브 " + wave + " 준비)으로 기록돼요."
                : "저장하면 지금 상태(웨이브 " + wave + " 준비)로 기록돼요.";
            UIKit.SetText(ui.leaveButton, SaveSystem.HasRun(stage.stageId)
                ? "저장하지 않고 나가기  <size=12>(마지막 저장은 남아요)</size>"
                : "저장하지 않고 나가기");
        }

        void ShowResult()
        {
            bool win = state == State.Win;
            ui.resultTitle.text = win ? "스테이지 클리어!" : "요새가 무너졌어요";
            ui.resultStars.gameObject.SetActive(win);
            ui.resultStars.text = TDGui.Stars(resultStars);
            ui.resultStats.text = "웨이브 " + (win ? stage.WaveCount : wave) + " / " + stage.WaveCount
                + "   ·   남은 체력 " + lives + " / " + stage.startLives
                + "   ·   처치 " + kills + "   ·   " + TDGui.FormatTime(playTime);

            var next = win ? NextStage() : null;
            bool hasPrimary = win ? next != null : lastSave != null;
            ui.resultPrimaryButton.gameObject.SetActive(hasPrimary);
            if (hasPrimary)
                UIKit.SetText(ui.resultPrimaryButton, win ? "다음 스테이지 · " + next.displayName : "마지막 저장에서 이어하기 · 웨이브 " + lastSave.wave);
            ui.resultNote.gameObject.SetActive(win && next == null);
            UIKit.Configure(ui.resultRetryButton, win ? "다시 하기" : "처음부터 다시",
                !win && lastSave == null ? UIButtonStyle.Primary : UIButtonStyle.Normal);

            ui.resultPanel.SetActive(true);
            hudDirty = true;
        }

        /// <summary>살아 있는 적마다 체력바 표시. 프리팹의 템플릿을 복제해 사용.</summary>
        void UpdateHealthBars()
        {
            if (ui.healthLayer == null || ui.healthBarTemplate == null) return;
            int used = 0;
            if (cam != null)
            {
                foreach (var e in enemies)
                {
                    if (e.dead) continue;
                    Vector3 sp = cam.WorldToScreenPoint(e.pos + Vector3.up * e.def.barHeight);
                    if (sp.z < 0f) continue;
                    Vector2 local;
                    // Screen Space - Overlay 캔버스라 카메라 인자는 null. 렌더 모드 변경 시 수정 필요
                    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(ui.healthLayer, sp, null, out local)) continue;

                    var bar = GetHealthBar(used++);
                    bar.root.anchoredPosition = local;
                    if (bar.fill != null)
                    {
                        float full = ui.healthBarTemplate.sizeDelta.x - 2f;
                        bar.fill.sizeDelta = new Vector2(full * Mathf.Clamp01(e.hp / e.maxHp), bar.fill.sizeDelta.y);
                    }
                    if (bar.fillImage != null) bar.fillImage.color = e.slowTime > 0f ? SlowedHpColor : HpColor;
                }
            }
            for (int i = used; i < healthBars.Count; i++)
                if (healthBars[i].root.gameObject.activeSelf) healthBars[i].root.gameObject.SetActive(false);
        }

        // 체력바 풀. 부족할 때만 생성하고 안 쓰는 것은 비활성화해 재사용
        HealthBar GetHealthBar(int index)
        {
            while (healthBars.Count <= index)
            {
                var root = Instantiate(ui.healthBarTemplate, ui.healthLayer);
                root.name = "HealthBar " + (healthBars.Count + 1);
                var fill = root.Find("Fill") as RectTransform;
                healthBars.Add(new HealthBar { root = root, fill = fill, fillImage = fill != null ? fill.GetComponent<Image>() : null });
            }
            var bar = healthBars[index];
            if (!bar.root.gameObject.activeSelf) bar.root.gameObject.SetActive(true);
            return bar;
        }

        // ------------------------------------------------------------------ 이펙트

        // 원형 이펙트. 풀링 없이 매번 생성/삭제하므로 대량 발생 시 최적화 1순위
        void Ring(Vector3 center, float radius, Material mat)
        {
            var lr = TDUtil.NewLine("Fx", dynamicRoot, mat, 0.06f, true);
            TDUtil.SetCircle(lr, center, radius * 0.3f, 32);
            effects.Add(new Fx { lr = lr, center = center, life = 0.45f, radius = radius });
        }

        void UpdateEffects(float dt)
        {
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                var f = effects[i];
                f.t += dt;
                float k = Mathf.Clamp01(f.t / f.life);
                if (f.lr)
                {
                    TDUtil.SetCircle(f.lr, f.center, f.radius * (0.3f + 0.7f * k), 32);
                    f.lr.widthMultiplier = 0.06f * (1f - k) + 0.005f;
                }
                if (k >= 1f)
                {
                    if (f.lr) Destroy(f.lr.gameObject);
                    effects.RemoveAt(i);
                }
            }
        }
    }
}