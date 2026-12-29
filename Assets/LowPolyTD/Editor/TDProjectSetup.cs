using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LowPolyTD.Game;

namespace LowPolyTD.EditorTools
{
    /// <summary>
    /// 프로젝트를 처음 열 때 로우폴리 프리팹, 게임 에셋, 스테이지 에셋을 만들고
    /// UI 프리팹 3개(Assets/LowPolyTD/UI)와 Title / StageSelect / Game 씬을 만든다.
    /// 씬을 Build Settings에 등록하고 Title 씬을 연다. 이후에는 Play만 누르면 된다.
    /// </summary>
    // 에디터가 로드될 때 정적 생성자를 자동으로 실행한다
    [InitializeOnLoad]
    public static class TDProjectSetup
    {
        // 씬, 에셋, 프리팹이 저장되는 경로
        const string SceneDir = "Assets/Scenes";
        const string TitlePath = SceneDir + "/" + GameSession.TitleScene + ".unity";
        const string SelectPath = SceneDir + "/" + GameSession.SelectScene + ".unity";
        const string GamePath = SceneDir + "/" + GameSession.GameScene + ".unity";
        const string AssetsPath = "Assets/LowPolyTD/GameAssets.asset";
        const string StageDir = "Assets/LowPolyTD/Stages";
        const string PrefabRoot = "Assets/LowPolyTD/Prefabs/";
        const string MatRoot = "Assets/LowPolyTD/Materials/LP_";
        const string UIDir = "Assets/LowPolyTD/UI";
        const string TitleUIPath = UIDir + "/TitleUI.prefab";
        const string SelectUIPath = UIDir + "/StageSelectUI.prefab";
        const string GameUIPath = UIDir + "/GameHUD.prefab";

        static TDProjectSetup()
        {
            // 에디터 초기화가 끝난 뒤 실행되도록 예약
            EditorApplication.delayCall += AutoSetup;
        }

        // 필요한 파일이 없으면 전체를 만들고, 있으면 Title 씬만 연다
        static void AutoSetup()
        {
            // 플레이 중이거나 플레이 모드로 전환 중이면 실행하지 않음
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            // 첫 실행이거나 UI가 프리팹으로 바뀌기 전의 프로젝트라면 전체를 한 번 (다시) 만든다
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TitlePath) == null
                || AssetDatabase.LoadAssetAtPath<GameObject>(TitleUIPath) == null)
            {
                BuildScenes();
                return;
            }
            // 저장된 적 없는 빈 씬이 열려 있으면 Title 씬으로 바꿔 연다
            var active = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && active.rootCount <= 2)
                EditorSceneManager.OpenScene(TitlePath);
        }

        // 메뉴: 씬 다시 만들기 (기존 UI 프리팹은 유지)
        [MenuItem("Tools/Low Poly TD/Build Scenes")]
        public static void BuildScenes()
        {
            BuildAll(false);
        }

        // 메뉴: UI 프리팹까지 기본 모양으로 다시 만들기
        [MenuItem("Tools/Low Poly TD/Rebuild UI Prefabs")]
        public static void RebuildUIPrefabs()
        {
            // 직접 고친 내용이 사라지므로 먼저 확인을 받음
            if (!EditorUtility.DisplayDialog("Low Poly TD",
                "TitleUI, StageSelectUI, GameHUD 프리팹을 기본 모양으로 다시 만들고 씬 3개도 다시 만들까요?\n프리팹을 직접 고친 내용은 사라져요.",
                "다시 만들기", "취소")) return;
            BuildAll(true);
        }

        // 에셋, UI 프리팹, 씬을 순서대로 만든다 (overwriteUI: 기존 UI 프리팹을 덮어쓸지 여부)
        static void BuildAll(bool overwriteUI)
        {
            // 작업 중인 씬이 있으면 저장 여부를 묻고, 취소하면 중단
            var active = EditorSceneManager.GetActiveScene();
            bool blankStart = string.IsNullOrEmpty(active.path) && active.rootCount <= 2;
            if (!blankStart && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // 모델 프리팹, 게임 에셋, 스테이지, 씬 폴더 준비
            if (!AssetDatabase.IsValidFolder("Assets/LowPolyTD/Prefabs")) LowPolyTDGenerator.Generate();
            var gameAssets = CreateOrUpdateGameAssets();
            var stages = CreateStagesIfMissing();
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets", "Scenes");

            // UI 프리팹을 만들 임시 빈 씬. 열려 있던 씬에 오브젝트가 남지 않게 한다
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!AssetDatabase.IsValidFolder(UIDir)) AssetDatabase.CreateFolder("Assets/LowPolyTD", "UI");
            // 화면별 UI 프리팹 저장
            var titleUI = SaveUIPrefab(TitleUIPath, () => TitleView.Build(), overwriteUI);
            var selectUI = SaveUIPrefab(SelectUIPath, () => StageSelectView.Build(), overwriteUI);
            var gameUI = SaveUIPrefab(GameUIPath, () => GameHUDView.Build(), overwriteUI);

            // 게임 씬: TDGame을 붙이고 에셋, 스테이지, UI 연결
            BuildScene(GamePath, gameUI, (go, ui) =>
            {
                var c = go.AddComponent<TDGame>();
                c.assets = gameAssets;
                c.stages = stages;
                c.ui = ui != null ? ui.GetComponent<GameHUDView>() : null;
            });
            // 스테이지 선택 씬: StageSelectScreen 연결
            BuildScene(SelectPath, selectUI, (go, ui) =>
            {
                var c = go.AddComponent<StageSelectScreen>();
                c.assets = gameAssets;
                c.stages = stages;
                c.ui = ui != null ? ui.GetComponent<StageSelectView>() : null;
            });
            // 타이틀 씬: TitleScreen 연결 (마지막에 만들어 이 씬이 열린 상태로 끝남)
            BuildScene(TitlePath, titleUI, (go, ui) =>
            {
                var c = go.AddComponent<TitleScreen>();
                c.assets = gameAssets;
                c.stages = stages;
                c.ui = ui != null ? ui.GetComponent<TitleView>() : null;
            });

            // Build Settings에서 기존 항목을 지우고 Title → StageSelect → Game 순서로 맨 앞에 등록
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == TitlePath || s.path == SelectPath || s.path == GamePath);
            scenes.Insert(0, new EditorBuildSettingsScene(GamePath, true));
            scenes.Insert(0, new EditorBuildSettingsScene(SelectPath, true));
            scenes.Insert(0, new EditorBuildSettingsScene(TitlePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            Debug.Log("[LowPolyTD] UI 프리팹 3개(" + UIDir + ")와 씬 3개(Title, StageSelect, Game)를 만들었어요. Title 씬에서 ▶ Play를 누르세요.");
        }

        // 메뉴: Title 씬을 열고 바로 플레이
        [MenuItem("Tools/Low Poly TD/Play From Title")]
        public static void PlayFromTitle()
        {
            // Title 씬이 없으면 먼저 생성
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TitlePath) == null) BuildScenes();
            // 다른 씬이 열려 있으면 저장 여부를 물은 뒤 Title 씬으로 이동
            if (EditorSceneManager.GetActiveScene().path != TitlePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(TitlePath);
            }
            EditorApplication.isPlaying = true;
        }

        // 메뉴: 저장 데이터 초기화
        [MenuItem("Tools/Low Poly TD/Reset Save Data")]
        public static void ResetSaves()
        {
            if (!EditorUtility.DisplayDialog("Low Poly TD", "모든 스테이지 기록과 중간 저장을 지울까요?", "지우기", "취소")) return;
            SaveSystem.ResetAll();
            Debug.Log("[LowPolyTD] 저장 데이터를 지웠어요: " + Application.persistentDataPath);
        }

        // 메뉴: 저장 폴더를 탐색기에서 열기
        [MenuItem("Tools/Low Poly TD/Open Save Folder")]
        public static void OpenSaveFolder()
        {
            // 폴더가 없으면 만든 뒤 연다
            System.IO.Directory.CreateDirectory(Application.persistentDataPath);
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        // ------------------------------------------------------------------ 보조 함수

        /// <summary>코드로 만든 UI를 프리팹으로 저장한다. overwrite가 아니면 기존 프리팹(직접 고친 내용)을 유지한다.</summary>
        static GameObject SaveUIPrefab(string path, System.Func<Component> build, bool overwrite)
        {
            // 기존 프리팹이 있고 덮어쓰기가 아니면 그대로 사용
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && !overwrite) return existing;
            // UI를 만들어 프리팹으로 저장한 뒤 씬의 임시 오브젝트 삭제
            var view = build();
            var prefab = PrefabUtility.SaveAsPrefabAsset(view.gameObject, path);
            UnityEngine.Object.DestroyImmediate(view.gameObject);
            return prefab;
        }

        // 카메라, 조명, UI, 컨트롤러가 들어 있는 씬을 만들어 저장한다
        static void BuildScene(string path, GameObject uiPrefab, System.Action<GameObject, GameObject> addController)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 메인 카메라: 단색 배경, 위에서 비스듬히 내려다보는 시점
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.63f, 0.79f, 0.89f);
            cam.fieldOfView = 38f;
            camGo.transform.SetPositionAndRotation(new Vector3(0f, 12.5f, -7.5f), Quaternion.Euler(60f, 0f, 0f));
            camGo.AddComponent<AudioListener>();

            // 방향 조명: 부드러운 그림자 사용
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            // UI 입력을 처리할 EventSystem과 UI 프리팹 배치
            UIKit.NewEventSystem();
            GameObject uiInstance = uiPrefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(uiPrefab) : null;

            // 화면을 제어할 오브젝트를 만들고, 전달받은 함수로 컴포넌트 연결
            var controller = new GameObject("Screen");
            addController(controller, uiInstance);
            Selection.activeGameObject = controller;

            EditorSceneManager.SaveScene(scene, path);
        }

        // 게임에서 쓸 프리팹과 머티리얼을 TDAssets 하나에 모아 연결한다
        static TDAssets CreateOrUpdateGameAssets()
        {
            // 기존 에셋이 있으면 재사용하고, 없으면 새로 생성
            var a = AssetDatabase.LoadAssetAtPath<TDAssets>(AssetsPath);
            bool isNew = a == null;
            if (isNew) a = ScriptableObject.CreateInstance<TDAssets>();
            // 타워 프리팹
            a.cannonTower = Prefab("Towers/CannonTower");
            a.laserTower = Prefab("Towers/LaserTower");
            a.slowTower = Prefab("Towers/SlowTower");
            a.buffTower = Prefab("Towers/BuffTower");
            a.antiAirTower = Prefab("Towers/AntiAirTower");
            // 적 프리팹
            a.slime = Prefab("Enemies/Slime");
            a.bat = Prefab("Enemies/Bat");
            a.golem = Prefab("Enemies/Golem");
            a.shieldBearer = Prefab("Enemies/ShieldBearer");
            // 타일과 장식 프리팹
            a.tileGround = Prefab("Tiles/TileGround");
            a.tileHigh = Prefab("Tiles/TileHighGround");
            a.tilePath = Prefab("Tiles/TilePath");
            a.propRock = Prefab("Tiles/PropRock");
            a.propTree = Prefab("Tiles/PropTree");
            // 머티리얼
            a.stoneMat = Mat("Stone");
            a.stoneDarkMat = Mat("StoneDark");
            a.goldMat = Mat("Gold");
            a.bannerMat = Mat("Banner");
            a.crystalMat = Mat("Crystal");
            a.iceMat = Mat("Ice");
            a.okMat = Mat("SlimeGreen");
            a.badMat = Mat("Missile");
            a.whiteMat = Mat("Ivory");
            // 새 에셋은 파일로 저장하고, 기존 것은 변경됨으로 표시
            if (isNew) AssetDatabase.CreateAsset(a, AssetsPath);
            else EditorUtility.SetDirty(a);
            return a;
        }

        /// <summary>아직 없는 기본 스테이지만 만든다. 직접 고친 스테이지는 덮어쓰지 않는다.</summary>
        static StageData[] CreateStagesIfMissing()
        {
            if (!AssetDatabase.IsValidFolder(StageDir)) AssetDatabase.CreateFolder("Assets/LowPolyTD", "Stages");
            // 기본 스테이지 중 파일이 없는 것만 저장
            foreach (var s in StageDefaults.Create())
            {
                string path = StageDir + "/" + s.stageId + ".asset";
                if (AssetDatabase.LoadAssetAtPath<StageData>(path) == null) AssetDatabase.CreateAsset(s, path);
            }
            AssetDatabase.SaveAssets();
            // 폴더 안의 모든 스테이지를 찾아 이름순 배열로 반환
            return AssetDatabase.FindAssets("t:StageData", new[] { StageDir })
                .Select(g => AssetDatabase.LoadAssetAtPath<StageData>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(s => s != null)
                .OrderBy(s => s.name)
                .ToArray();
        }

        // 프리팹을 불러온다 (없으면 경고 출력)
        static GameObject Prefab(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + path + ".prefab");
            if (go == null) Debug.LogWarning("[LowPolyTD] Prefab not found: " + path);
            return go;
        }

        // 이름으로 머티리얼을 불러온다
        static Material Mat(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(MatRoot + name + ".mat");
        }
    }
}