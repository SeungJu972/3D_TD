using UnityEngine;

namespace LowPolyTD.Game
{
    /// <summary>기본 스테이지 4개의 초기값. TDProjectSetup이 에셋으로 저장함.</summary>
    // 에셋이 이미 있으면 여기 값을 바꿔도 반영 안 됨. 밸런스 조정은 Assets/LowPolyTD/Stages 에셋에서 할 것
    // 여기 값으로 되돌리려면 해당 에셋을 지우고 Tools > Low Poly TD > Build Scenes 실행 (씬 3개도 재생성됨)
    public static class StageDefaults
    {
        public static StageData[] Create()
        {
            // 인자 순서: id, 이름, 설명 / 골드, 라이프, hpGrowth, 하늘색 / path / highCells / trees / rocks / waves...
            // 좌표는 (x, y) 쌍을 나열. y는 위에서부터의 행
            // 설명 문구에 전투 수치(골렘 감속 절반, 방패병 정면 피해 절반)가 들어 있으니 수치 변경 시 같이 수정
            return new[]
            {
                // 6웨이브
                Make("stage1", "1. 초원 입구",
                    "타워 설치와 웨이브 흐름을 익히는 첫 스테이지. 후반에 박쥐가 날아와요.",
                    300, 20, 1.10f, new Color(0.63f, 0.79f, 0.89f),
                    C(0, 1, 4, 1, 4, 5, 8, 5, 8, 2, 11, 2),
                    C(2, 3, 2, 4, 6, 2, 6, 3, 10, 4, 10, 5, 6, 6),
                    C(0, 7, 1, 6, 5, 7),
                    C(11, 7, 9, 0, 0, 4),
                    "slime:6", "slime:10", "slime:10, bat:4", "slime:12", "bat:8, slime:6", "slime:14, bat:6"),

                // 8웨이브, 골렘 첫 등장
                Make("stage2", "2. 바위 협곡",
                    "길이 크게 꺾이는 협곡. 단단한 골렘이 처음 등장해요. 감속은 골렘에게 절반만 통해요.",
                    320, 20, 1.12f, new Color(0.70f, 0.78f, 0.84f),
                    C(0, 6, 3, 6, 3, 1, 7, 1, 7, 6, 11, 6),
                    C(5, 3, 5, 4, 1, 3, 9, 3, 9, 4, 5, 6),
                    C(5, 7, 0, 3, 10, 0),
                    C(5, 0, 0, 0, 11, 0, 10, 2, 1, 0),
                    "slime:10", "slime:8, bat:5", "slime:10, golem:1", "bat:10", "golem:2, slime:12",
                    "slime:10, bat:8", "golem:3, bat:8", "golem:4, slime:16, bat:10"),

                // 9웨이브, 방패병 첫 등장
                Make("stage3", "3. 고원 요새",
                    "고지대가 많은 지형. 방패병은 정면 공격을 절반만 받으니 길 옆과 뒤에서 노리세요.",
                    350, 20, 1.13f, new Color(0.78f, 0.80f, 0.74f),
                    C(0, 4, 3, 4, 3, 1, 6, 1, 6, 6, 9, 6, 9, 3, 11, 3),
                    C(1, 2, 4, 3, 5, 3, 4, 4, 7, 3, 8, 4, 10, 5, 10, 1, 1, 6),
                    C(0, 0, 11, 7, 4, 7),
                    C(8, 0, 0, 7, 11, 0),
                    "slime:10", "shield:4, slime:6", "bat:8, slime:6", "golem:2, shield:4", "slime:12, bat:8",
                    "shield:8", "golem:3, bat:10", "shield:8, golem:3", "golem:5, shield:8, bat:12"),

                // 10웨이브, 전체 적 조합
                Make("stage4", "4. 하늘 성채",
                    "구불구불한 긴 길과 대규모 박쥐 떼. 지금까지 배운 모든 조합이 필요해요.",
                    400, 20, 1.12f, new Color(0.86f, 0.74f, 0.68f),
                    C(0, 1, 10, 1, 10, 4, 1, 4, 1, 7, 11, 7),
                    C(3, 2, 7, 3, 5, 5, 8, 6, 11, 3, 0, 5),
                    C(11, 0, 0, 0, 4, 6),
                    C(6, 6, 2, 2),
                    "slime:8", "slime:12", "slime:8, bat:6", "slime:10, golem:2", "shield:6, slime:8",
                    "bat:10, slime:8", "golem:4, shield:6", "slime:10, bat:10, golem:3", "shield:10, bat:12",
                    "golem:6, shield:8, bat:14, slime:16"),
            };
        }

        // path/high/trees/rocks가 모두 같은 타입이라 순서가 바뀌어도 컴파일 에러가 나지 않음
        static StageData Make(string id, string displayName, string description, int gold, int lives, float hpGrowth,
            Color sky, Vector2Int[] path, Vector2Int[] high, Vector2Int[] trees, Vector2Int[] rocks, params string[] waves)
        {
            var s = ScriptableObject.CreateInstance<StageData>();
            s.name = id;
            // 에셋 파일명, 세이브 파일명, 스테이지 정렬 기준으로 모두 쓰임
            s.stageId = id;
            s.displayName = displayName;
            s.description = description;
            // 맵 크기는 12x8 고정. 다른 크기가 필요하면 인자로 빼거나 에셋에서 수정
            s.width = 12;
            s.height = 8;
            s.path = path;
            s.highCells = high;
            s.trees = trees;
            s.rocks = rocks;
            s.skyColor = sky;
            s.startGold = gold;
            s.startLives = lives;
            s.hpGrowth = hpGrowth;
            s.waves = waves;
            return s;
        }

        // x, y 나열 → Vector2Int 배열. 개수가 홀수면 마지막 값은 에러 없이 버려짐
        static Vector2Int[] C(params int[] xy)
        {
            var cells = new Vector2Int[xy.Length / 2];
            for (int i = 0; i < cells.Length; i++) cells[i] = new Vector2Int(xy[i * 2], xy[i * 2 + 1]);
            return cells;
        }
    }
}