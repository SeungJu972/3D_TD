using UnityEngine;
using UnityEngine.Rendering;

namespace LowPolyTD.Game
{
    // 화면 공용 생성/검색/씬 세팅 유틸
    public static class TDUtil
    {
        // pos, rot은 월드 기준. 풀링 없이 매번 Instantiate
        public static GameObject SpawnPrefab(GameObject prefab, Vector3 pos, Quaternion rot, Transform parent, string objectName)
        {
            GameObject go;
            if (prefab != null)
            {
                go = Object.Instantiate(prefab, pos, rot, parent);
            }
            else
            {
                // 프리팹 참조가 빠져도 화면이 동작하도록 큐브로 대체. 로그가 없으니 큐브가 보이면 TDAssets 연결 확인
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(pos + Vector3.up * 0.25f, rot);
                go.transform.localScale = Vector3.one * 0.5f;
            }
            go.name = objectName;
            return go;
        }

        // 기본 도형 생성 (요새, 포탄, 레이저 빔 등). 충돌 판정을 쓰지 않으므로 콜라이더는 제거
        // localPos는 parent 기준. TDGame은 월드 좌표를 그대로 넘기므로 dynamicRoot가 원점에 있어야 함
        public static Transform Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool shadows = true)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            var tr = go.transform;
            tr.SetParent(parent, false);
            tr.localPosition = localPos;
            tr.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return tr;
        }

        // 월드 좌표 기준이라 parent를 옮겨도 선은 따라가지 않음. mat이 null이면 마젠타로 보임
        public static LineRenderer NewLine(string objectName, Transform parent, Material mat, float width, bool loop)
        {
            var go = new GameObject(objectName);
            if (parent != null) go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.widthMultiplier = width;
            lr.numCornerVertices = 2;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            if (mat != null) lr.sharedMaterial = mat;
            return lr;
        }

        // XZ 평면에 원을 그림. NewLine에서 loop = true로 만들어야 끝이 닫힘
        public static void SetCircle(LineRenderer lr, Vector3 center, float radius, int segments = 48)
        {
            lr.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                lr.SetPosition(i, center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
        }

        // 자기 자신 포함 깊이 우선 검색. 비활성 오브젝트도 포함하고, 이름이 겹치면 첫 번째를 반환
        public static Transform FindDeep(Transform root, string childName)
        {
            if (root.name == childName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), childName);
                if (found != null) return found;
            }
            return null;
        }

        // MainCamera 태그로 찾고, 없으면 생성. 씬 카메라의 배경과 클리핑 설정은 여기 값으로 덮어씀
        public static Camera SetupCamera(Color sky)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = sky;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            return cam;
        }

        // 씬의 조명 설정은 실행 시 여기 값으로 덮어씀. 인스펙터에서 바꿔도 반영되지 않으니 조명 톤은 여기서 수정
        // 이름으로 찾으므로 "Directional Light" 이름을 바꾸면 조명이 하나 더 생김
        public static void SetupLight()
        {
            var lightGo = GameObject.Find("Directional Light");
            Light sun = lightGo != null ? lightGo.GetComponent<Light>() : null;
            if (sun == null)
            {
                lightGo = new GameObject("Directional Light");
                sun = lightGo.AddComponent<Light>();
            }
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.82f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.64f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.40f, 0.37f);
            // 프로젝트 전역 설정. URP에서는 무시되므로 URP Asset의 Shadow Distance를 조정할 것
            QualitySettings.shadowDistance = 40f;
        }

        // 에디터에서는 Application.Quit()이 동작하지 않아 플레이 모드를 종료
        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}