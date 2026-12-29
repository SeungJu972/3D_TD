using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LowPolyTD.EditorTools
{
    /// <summary>
    /// lowpoly_models.json 데이터를 읽어 메시, 머티리얼, 프리팹을 자동으로 만드는 에디터 도구.
    /// 임포트 직후 한 번 자동 실행되며, 이후에는 Tools > Low Poly TD 메뉴에서 다시 실행할 수 있다.
    /// </summary>
    // 에디터가 로드될 때 정적 생성자를 자동으로 실행한다
    [InitializeOnLoad]
    public static class LowPolyTDGenerator
    {
        // 데이터와 생성된 에셋이 저장되는 경로
        const string RootDir = "Assets/LowPolyTD";
        const string DataPath = RootDir + "/Data/lowpoly_models.json";
        const string MeshDir = RootDir + "/Meshes";
        const string MatDir = RootDir + "/Materials";
        const string PrefabDir = RootDir + "/Prefabs";

        static LowPolyTDGenerator()
        {
            // 에디터 초기화가 끝난 뒤 실행되도록 예약
            EditorApplication.delayCall += AutoGenerateOnce;
        }

        // 프리팹 폴더가 아직 없을 때만 자동으로 생성한다
        static void AutoGenerateOnce()
        {
            // 플레이 중이거나 플레이 모드로 전환 중이면 실행하지 않음
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            // 이미 생성된 적이 있으면 건너뜀
            if (AssetDatabase.IsValidFolder(PrefabDir)) return;
            // 데이터 파일이 없으면 건너뜀
            if (!File.Exists(DataPath)) return;
            Generate();
        }

        // 메뉴: 전체 에셋 생성
        [MenuItem("Tools/Low Poly TD/Generate Assets")]
        public static void Generate()
        {
            if (!File.Exists(DataPath))
            {
                Debug.LogError("[LowPolyTD] Data file not found: " + DataPath);
                return;
            }

            // JSON을 읽어 C# 객체로 변환
            var lib = JsonUtility.FromJson<Library>(File.ReadAllText(DataPath));
            // 저장할 폴더 준비
            EnsureFolder(RootDir, "Meshes");
            EnsureFolder(RootDir, "Materials");
            EnsureFolder(RootDir, "Prefabs");

            // 머티리얼을 먼저 만들고, 이를 사용해 모델을 하나씩 생성
            var mats = BuildMaterials(lib.palette);
            foreach (var model in lib.models)
                BuildModel(model, mats);

            // 변경 사항을 저장하고 에셋 목록 갱신
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[LowPolyTD] Generated {lib.models.Length} prefabs in {PrefabDir}");
        }

        // 메뉴: 생성된 프리팹을 현재 씬에 한꺼번에 배치
        [MenuItem("Tools/Low Poly TD/Create Showcase In Scene")]
        public static void CreateShowcase()
        {
            // 프리팹이 없으면 먼저 생성
            if (!AssetDatabase.IsValidFolder(PrefabDir)) Generate();
            // 프리팹 폴더 안의 모든 프리팹 검색
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir });
            var parent = new GameObject("LowPolyTD_Showcase");
            for (int i = 0; i < guids.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (prefab == null) continue;
                // 프리팹 연결을 유지한 채 씬에 생성
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.transform.SetParent(parent.transform, false);
                // 한 줄에 5개씩, 1.6 간격으로 배치
                inst.transform.localPosition = new Vector3((i % 5) * 1.6f, 0f, (i / 5) * 1.6f);
                inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // 기본 카메라를 바라보도록 회전
            }
            // Ctrl+Z로 되돌릴 수 있도록 등록
            Undo.RegisterCreatedObjectUndo(parent, "Create LowPolyTD Showcase");
            Selection.activeGameObject = parent;
        }

        // ---------------------------------------------------------------- 머티리얼

        // 팔레트의 색상마다 머티리얼을 하나씩 만든다
        static Material[] BuildMaterials(PaletteEntry[] palette)
        {
            // 렌더 파이프라인에 맞는 셰이더 선택 (URP → HDRP → 기본 Standard)
            Shader shader = null;
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("HDRP/Lit");
            }
            if (shader == null) shader = Shader.Find("Standard");

            var result = new Material[palette.Length];
            for (int i = 0; i < palette.Length; i++)
            {
                var p = palette[i];
                string path = $"{MatDir}/LP_{p.name}.mat";
                // 기존 머티리얼이 있으면 재사용하고, 없으면 새로 생성
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool isNew = mat == null;
                if (isNew) mat = new Material(shader);
                else if (mat.shader != shader) mat.shader = shader;

                // 색상 적용 (셰이더마다 프로퍼티 이름이 달라 둘 다 확인)
                var c = new Color(p.color[0], p.color[1], p.color[2], 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
                // 매끄러움을 낮춰 무광 느낌으로 설정
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.15f);
                // 발광 값이 있으면 Emission 활성화
                if (p.emission > 0f && mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", c * p.emission);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }

                // 새 머티리얼은 파일로 저장하고, 기존 것은 변경됨으로 표시
                if (isNew) AssetDatabase.CreateAsset(mat, path);
                else EditorUtility.SetDirty(mat);
                result[i] = mat;
            }
            return result;
        }

        // ---------------------------------------------------------------- 모델

        // 모델 데이터 하나로 메시와 프리팹을 만든다
        static void BuildModel(ModelData m, Material[] mats)
        {
            // 카테고리별 폴더를 만들고, 이전 메시 파일이 있으면 삭제
            EnsureFolder(PrefabDir, m.category);
            string meshPath = $"{MeshDir}/{m.name}_Meshes.asset";
            if (AssetDatabase.LoadMainAssetAtPath(meshPath) != null) AssetDatabase.DeleteAsset(meshPath);

            // 프리팹의 최상위 오브젝트와 파트 목록 준비
            var root = new GameObject(m.name);
            var parts = new Transform[m.parts.Length];
            Mesh mainMesh = null;

            for (int i = 0; i < m.parts.Length; i++)
            {
                var p = m.parts[i];
                // 파트 오브젝트를 만들고 부모에 연결 (parent가 음수면 최상위에 연결)
                var go = new GameObject(p.name);
                Transform parent = p.parent < 0 ? root.transform : parts[p.parent];
                go.transform.SetParent(parent, false);
                go.transform.localPosition = V(p.pos, 0);
                parts[i] = go.transform;

                if (p.verts == null || p.verts.Length == 0) continue; // 메시가 없는 위치 표시용 파트 (예: FirePoint)

                // float 배열을 3개씩 묶어 정점과 법선 벡터로 변환
                int n = p.verts.Length / 3;
                var verts = new Vector3[n];
                var normals = new Vector3[n];
                for (int k = 0; k < n; k++)
                {
                    verts[k] = V(p.verts, k * 3);
                    normals[k] = V(p.normals, k * 3);
                }

                // 메시 생성
                var mesh = new Mesh { name = $"{m.name}_{p.name}" };
                mesh.vertices = verts;
                mesh.normals = normals;
                // 머티리얼별로 서브메시를 나누고 삼각형 정보 설정
                mesh.subMeshCount = p.subs.Length;
                var rendererMats = new Material[p.subs.Length];
                for (int s = 0; s < p.subs.Length; s++)
                {
                    mesh.SetTriangles(p.subs[s].tris, s);
                    rendererMats[s] = mats[p.subs[s].mat];
                }
                // 메시의 경계 영역 계산
                mesh.RecalculateBounds();

                // 첫 메시는 에셋 파일로 만들고, 나머지는 그 파일 안에 추가
                if (mainMesh == null)
                {
                    AssetDatabase.CreateAsset(mesh, meshPath);
                    mainMesh = mesh;
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(mesh, mainMesh);
                }

                // 메시와 머티리얼을 화면에 그리는 컴포넌트 추가
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = rendererMats;
            }

            // 콜라이더, 포탑, 애니메이션 컴포넌트 추가
            AddCollider(root);
            AddTurret(m, parts, root);
            AddAnimator(m, parts, root);

            // 프리팹으로 저장한 뒤 씬에 만든 임시 오브젝트 삭제
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{m.category}/{m.name}.prefab");
            UnityEngine.Object.DestroyImmediate(root);
        }

        // 모든 파트를 감싸는 BoxCollider를 추가한다
        static void AddCollider(GameObject root)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var mb = filter.sharedMesh.bounds;
                // 경계 상자의 꼭짓점 8개를 최상위 기준 좌표로 바꿔 영역에 포함
                for (int c = 0; c < 8; c++)
                {
                    // c의 비트 값으로 x, y, z 방향의 부호(-/+)를 결정
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3(
                        (c & 1) == 0 ? -1f : 1f, (c & 2) == 0 ? -1f : 1f, (c & 4) == 0 ? -1f : 1f));
                    var p = root.transform.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            // 메시가 하나도 없으면 콜라이더를 만들지 않음
            if (!any) return;
            var box = root.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
        }

        // "Turret" 파트가 있는 모델에 포탑 회전 컴포넌트를 추가한다
        static void AddTurret(ModelData m, Transform[] parts, GameObject root)
        {
            var yaw = Find(m, parts, "Turret");
            if (yaw == null) return;
            var turret = root.AddComponent<TowerTurret>();
            // 좌우 회전 파트
            turret.yawPart = yaw;
            // 상하 회전 파트 (Barrel이 없으면 Launcher 사용)
            turret.pitchPart = Find(m, parts, "Barrel");
            if (turret.pitchPart == null) turret.pitchPart = Find(m, parts, "Launcher");
            // 발사 위치
            turret.firePoint = Find(m, parts, "FirePoint");
            // 데이터에 최대 상하 각도가 있으면 적용
            if (m.maxPitch > 0f) turret.maxPitch = m.maxPitch;
        }

        // 애니메이션 데이터가 있으면 LowPolyAnimator를 추가한다
        static void AddAnimator(ModelData m, Transform[] parts, GameObject root)
        {
            if (m.anims == null || m.anims.Length == 0) return;
            var animator = root.AddComponent<LowPolyAnimator>();
            foreach (var a in m.anims)
            {
                var target = Find(m, parts, a.part);
                // 대상 파트를 찾지 못하면 건너뜀
                if (target == null) continue;
                animator.entries.Add(new LowPolyAnimator.Entry
                {
                    // 문자열을 enum 값으로 변환 (대소문자 무시)
                    kind = (LowPolyAnimator.Kind)Enum.Parse(typeof(LowPolyAnimator.Kind), a.kind, true),
                    target = target,
                    axis = V(a.axis, 0),
                    amount = a.amount,
                    speed = a.speed,
                    phase = a.phase
                });
            }
        }

        // ---------------------------------------------------------------- 보조 함수

        // 이름으로 파트를 찾는다 (없으면 null)
        static Transform Find(ModelData m, Transform[] parts, string name)
        {
            for (int i = 0; i < m.parts.Length; i++)
                if (m.parts[i].name == name) return parts[i];
            return null;
        }

        // 배열의 offset 위치부터 값 3개를 Vector3로 변환한다
        static Vector3 V(float[] a, int offset)
        {
            if (a == null || a.Length < offset + 3) return Vector3.zero;
            return new Vector3(a[offset], a[offset + 1], a[offset + 2]);
        }

        // 폴더가 없으면 새로 만든다
        static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        // ---------------------------------------------------------------- JSON 데이터 구조

        // 전체 데이터 (색상 팔레트 + 모델 목록)
        [Serializable] public class Library { public PaletteEntry[] palette; public ModelData[] models; }
        // 색상 하나의 정보 (이름, RGB, 발광 세기)
        [Serializable] public class PaletteEntry { public string name; public float[] color; public float emission; }
        // 모델 하나의 정보
        [Serializable]
        public class ModelData
        {
            public string name;
            public string category;
            public float maxPitch;
            public PartData[] parts;
            public AnimData[] anims;
        }
        // 모델을 이루는 파트 하나의 정보
        [Serializable]
        public class PartData
        {
            public string name;
            // 부모 파트 번호 (음수면 최상위)
            public int parent;
            public float[] pos;
            public float[] verts;
            public float[] normals;
            public SubMeshData[] subs;
        }
        // 서브메시 정보 (머티리얼 번호, 삼각형 인덱스)
        [Serializable] public class SubMeshData { public int mat; public int[] tris; }
        // 파트 애니메이션 정보 (종류, 대상, 축, 크기, 속도, 시작 위상)
        [Serializable]
        public class AnimData
        {
            public string kind;
            public string part;
            public float[] axis;
            public float amount;
            public float speed;
            public float phase;
        }
    }
}