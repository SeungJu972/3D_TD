using System.Collections.Generic;
using UnityEngine;

namespace LowPolyTD.Game
{
    /// <summary>스테이지 1개의 그리드, 경로, 지형. 게임과 메뉴 미리보기에서 공용으로 사용.</summary>
    public class StageMap
    {
        // 타일 윗면 높이. 타일 프리팹 모델 높이에 맞춘 값이라 모델 변경 시 같이 수정
        public const float GroundTop = 0.3f, HighTop = 0.8f, PathTop = 0.2f, FlyHeight = 1.4f;

        public readonly StageData data;
        // 최소 4로 보정된 값. data.width/height 대신 이 값을 쓸 것
        public readonly int W, H;
        public readonly HashSet<Vector2Int> pathCells = new HashSet<Vector2Int>();
        public readonly HashSet<Vector2Int> highCells = new HashSet<Vector2Int>();
        // 나무 + 바위. 타워 점유는 포함하지 않음
        public readonly HashSet<Vector2Int> blocked = new HashSet<Vector2Int>();
        readonly List<Vector2Int> trees = new List<Vector2Int>();
        readonly List<Vector2Int> rocks = new List<Vector2Int>();

        // path의 꺾임점만 월드 좌표로 변환한 것 (칸 단위 아님)
        public Vector3[] pathWorld;
        public float pathLength;
        public LineRenderer portal;

        public Vector3 SpawnPos { get { return pathWorld[0]; } }
        public Vector3 FortressPos { get { return pathWorld[pathWorld.Length - 1]; } }

        // 생성 시점의 데이터로 고정됨. 이후 StageData를 수정하면 새로 만들어야 함
        public StageMap(StageData stage)
        {
            data = stage;
            W = Mathf.Max(4, stage.width);
            H = Mathf.Max(4, stage.height);
            // path가 없거나 점이 2개 미만이면 가운데 행 가로 직선으로 대체 (에러 없음)
            Vector2Int[] wp = stage.path != null && stage.path.Length >= 2
                ? stage.path
                : new[] { new Vector2Int(0, H / 2), new Vector2Int(W - 1, H / 2) };

            // 꺾임점 사이를 한 칸씩 채움. 맵 밖 좌표는 경계로 당김
            // 대각선 구간도 에러 없이 처리되지만 타일과 실제 이동 경로(직선)가 어긋날 수 있음
            for (int i = 0; i < wp.Length - 1; i++)
            {
                Vector2Int c = Clamp(wp[i]);
                Vector2Int end = Clamp(wp[i + 1]);
                // guard는 무한 루프 방지용
                for (int guard = 0; guard < 1000; guard++)
                {
                    pathCells.Add(c);
                    if (c == end) break;
                    c += new Vector2Int(System.Math.Sign(end.x - c.x), System.Math.Sign(end.y - c.y));
                }
            }
            AddCells(stage.highCells, highCells, null);
            AddCells(stage.trees, blocked, trees);
            AddCells(stage.rocks, blocked, rocks);

            pathWorld = new Vector3[wp.Length];
            pathLength = 0f;
            for (int i = 0; i < wp.Length; i++)
            {
                pathWorld[i] = CellToWorld(Clamp(wp[i]), PathTop);
                if (i > 0) pathLength += Vector3.Distance(pathWorld[i - 1], pathWorld[i]);
            }
        }

        // 맵 밖, 길과 겹침, 중복 좌표는 로그 없이 제외. 배치한 게 안 보이면 좌표부터 확인
        void AddCells(Vector2Int[] source, HashSet<Vector2Int> set, List<Vector2Int> list)
        {
            if (source == null) return;
            foreach (var c in source)
            {
                if (!InBounds(c) || pathCells.Contains(c) || set.Contains(c)) continue;
                set.Add(c);
                if (list != null) list.Add(c);
            }
        }

        Vector2Int Clamp(Vector2Int c)
        {
            return new Vector2Int(Mathf.Clamp(c.x, 0, W - 1), Mathf.Clamp(c.y, 0, H - 1));
        }

        public bool InBounds(Vector2Int c)
        {
            return c.x >= 0 && c.y >= 0 && c.x < W && c.y < H;
        }

        // 지형만 검사. 이미 타워가 있는지는 호출부에서 확인
        public bool IsBuildable(Vector2Int c)
        {
            return InBounds(c) && !pathCells.Contains(c) && !blocked.Contains(c);
        }

        // 맵 중심 = 월드 원점, 1칸 = 1유닛. 행(y)이 커질수록 -z 방향. 역변환은 TryPickCell에 있으니 수식 변경 시 같이 수정
        public Vector3 CellToWorld(Vector2Int c, float y)
        {
            return new Vector3(c.x - W * 0.5f + 0.5f, y, H * 0.5f - 0.5f - c.y);
        }

        public float CellTop(Vector2Int c)
        {
            return pathCells.Contains(c) ? PathTop : highCells.Contains(c) ? HighTop : GroundTop;
        }

        /// <summary>시작점에서 distance만큼 떨어진 경로 위 좌표. 끝을 넘으면 처음으로 순환하므로 도착 판정에는 쓰지 말 것.</summary>
        public Vector3 PointAt(float distance, out Vector3 direction)
        {
            distance = Mathf.Repeat(distance, Mathf.Max(0.01f, pathLength));
            for (int i = 1; i < pathWorld.Length; i++)
            {
                float seg = Vector3.Distance(pathWorld[i - 1], pathWorld[i]);
                if (distance <= seg || i == pathWorld.Length - 1)
                {
                    direction = (pathWorld[i] - pathWorld[i - 1]).normalized;
                    return Vector3.Lerp(pathWorld[i - 1], pathWorld[i], seg > 0f ? Mathf.Clamp01(distance / seg) : 0f);
                }
                distance -= seg;
            }
            direction = Vector3.forward;
            return pathWorld[0];
        }

        // 좌표가 전부 월드 원점 기준이므로 parent는 원점에 둘 것. 옮기면 경로, 클릭 판정과 어긋남
        public Transform Build(TDAssets a, Transform parent)
        {
            // 에셋이 없어도 중단하지 않도록 빈 TDAssets로 대체
            if (a == null) a = ScriptableObject.CreateInstance<TDAssets>();
            var root = new GameObject("Map").transform;
            if (parent != null) root.SetParent(parent, false);

            for (int x = 0; x < W; x++)
            {
                for (int z = 0; z < H; z++)
                {
                    var cell = new Vector2Int(x, z);
                    GameObject prefab = pathCells.Contains(cell) ? a.tilePath : highCells.Contains(cell) ? a.tileHigh : a.tileGround;
                    TDUtil.SpawnPrefab(prefab, CellToWorld(cell, 0f), Quaternion.identity, root, "Tile " + x + "," + z);
                }
            }
            // 회전은 좌표 기반 고정값. 랜덤이 아니라 매번 같은 모양
            foreach (var c in trees)
                TDUtil.SpawnPrefab(a.propTree, CellToWorld(c, CellTop(c)), Quaternion.Euler(0f, c.x * 47f, 0f), root, "Tree");
            foreach (var c in rocks)
                TDUtil.SpawnPrefab(a.propRock, CellToWorld(c, CellTop(c)), Quaternion.Euler(0f, c.y * 61f, 0f), root, "Rock");

            BuildFortress(a, root);
            portal = TDUtil.NewLine("Portal", root, a.crystalMat, 0.06f, true);
            TDUtil.SetCircle(portal, SpawnPos + Vector3.up * 0.03f, 0.36f);
            return root;
        }

        // 요새는 프리팹 없이 기본 도형으로 조립: 본체, 모서리 탑 4개와 지붕, 깃대, 깃발
        void BuildFortress(TDAssets a, Transform parent)
        {
            var root = new GameObject("Fortress").transform;
            root.SetParent(parent, false);
            root.position = FortressPos;
            TDUtil.Prim(PrimitiveType.Cube, root, new Vector3(0f, 0.22f, 0f), new Vector3(0.62f, 0.44f, 0.62f), a.stoneMat);
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    TDUtil.Prim(PrimitiveType.Cylinder, root, new Vector3(0.3f * i, 0.32f, 0.3f * j), new Vector3(0.22f, 0.32f, 0.22f), a.stoneMat);
                    var roof = TDUtil.Prim(PrimitiveType.Cube, root, new Vector3(0.3f * i, 0.7f, 0.3f * j), new Vector3(0.2f, 0.12f, 0.2f), a.bannerMat);
                    roof.localRotation = Quaternion.Euler(0f, 45f, 0f);
                }
            }
            TDUtil.Prim(PrimitiveType.Cylinder, root, new Vector3(0f, 0.75f, 0f), new Vector3(0.03f, 0.3f, 0.03f), a.stoneDarkMat);
            TDUtil.Prim(PrimitiveType.Cube, root, new Vector3(0.12f, 0.95f, 0f), new Vector3(0.22f, 0.13f, 0.02f), a.goldMat);
        }

        /// <summary>화면 좌표 → 칸. IMGUI 좌표(좌상단 원점, 픽셀) 기준이라 Input.mousePosition을 그대로 넣으면 상하가 뒤집힘. false면 cell 값은 무시.</summary>
        public bool TryPickCell(Camera cam, Vector2 guiPos, out Vector2Int cell)
        {
            cell = default(Vector2Int);
            if (cam == null) return false;
            Ray ray = cam.ScreenPointToRay(new Vector3(guiPos.x, Screen.height - guiPos.y, 0f));
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return false;
            // 칸마다 높이가 달라 지면 높이로 먼저 교차한 뒤, 해당 칸의 실제 높이로 최대 3회 재계산
            float y = GroundTop;
            for (int iter = 0; iter < 3; iter++)
            {
                float dist = (y - ray.origin.y) / ray.direction.y;
                if (dist < 0f) return false;
                Vector3 p = ray.origin + ray.direction * dist;
                var c = new Vector2Int(Mathf.FloorToInt(p.x + W * 0.5f), Mathf.FloorToInt(H * 0.5f - p.z));
                if (!InBounds(c)) return false;
                cell = c;
                float top = CellTop(c);
                if (Mathf.Approximately(top, y)) return true;
                y = top; // 높이가 다른 칸이면 실제 높이로 다시 교차
            }
            return true;
        }

        /// <summary>맵 전체가 보이도록 카메라 배치. uiPad는 상하 UI 여백 배율. zoom은 거리 배율이라 클수록 멀어짐.</summary>
        public void FitCamera(Camera cam, float pitch, float fov, float yaw, Vector3 focusOffset, float uiPad, float zoom)
        {
            if (cam == null) return;
            cam.fieldOfView = fov;
            float p = pitch * Mathf.Deg2Rad;
            float halfV = fov * 0.5f * Mathf.Deg2Rad;
            float halfH = Mathf.Atan(Mathf.Tan(halfV) * cam.aspect);
            // 가로/세로 각각 필요한 거리를 구해 큰 쪽 사용. +0.5, +0.6, +0.8은 여백 보정값
            // yaw는 계산에 반영하지 않으므로 크게 돌리면 맵 모서리가 잘릴 수 있음
            float needW = (W * 0.5f + 0.5f) / Mathf.Tan(halfH);
            float needD = ((H * 0.5f + 0.6f) * Mathf.Sin(p) + 0.8f) / Mathf.Tan(halfV) * uiPad;
            float dist = Mathf.Max(needW, needD) * zoom;
            cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 focus = new Vector3(0f, 0.3f, -0.2f) + focusOffset;
            cam.transform.position = focus - cam.transform.forward * dist;
        }
    }
}