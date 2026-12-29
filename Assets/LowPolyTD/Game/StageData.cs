using System.Collections.Generic;
using UnityEngine;

namespace LowPolyTD.Game
{
    // ParseWave 결과 전달용. 직렬화 대상 아님
    public struct WaveGroup
    {
        public string enemy;
        public int count;
    }

    /// <summary>스테이지 1개 분량의 데이터 (맵, 시작 자원, 웨이브). 에셋 위치: Assets/LowPolyTD/Stages</summary>
    // 필드명을 바꾸면 기존 에셋 값이 유실됨. 변경 시 FormerlySerializedAs 사용
    [CreateAssetMenu(menuName = "Low Poly TD/Stage", fileName = "Stage")]
    public class StageData : ScriptableObject
    {
        // 세이브 파일명으로 쓰임 (SaveSystem). 기본값이 stage1이라 새 에셋 생성 시 반드시 변경. 중복 검사 없음
        [Tooltip("Save files use this id. Keep it unique and don't change it after release.")]
        public string stageId = "stage1";
        public string displayName = "스테이지";
        [TextArea(2, 4)] public string description;

        // 좌표계: x = 열, y = 위에서부터의 행. 월드 좌표와 방향이 다르니 주의
        [Header("Map (cell x = column, y = row from the top)")]
        public int width = 12;
        public int height = 8;
        // 꺾이는 지점만 입력. 대각선 불가, 마지막 점 = 요새. 여기서는 검증하지 않음
        [Tooltip("Waypoints of the enemy path. Each step must be horizontal or vertical. Last point = fortress.")]
        public Vector2Int[] path;
        public Vector2Int[] highCells;
        public Vector2Int[] trees;
        public Vector2Int[] rocks;
        public Color skyColor = new Color(0.63f, 0.79f, 0.89f);

        [Header("Rules")]
        public int startGold = 300;
        public int startLives = 20;
        // 웨이브마다 곱해지는 배율. 1.12 기준 10웨이브 뒤 약 3.1배라 조금만 올려도 후반 난이도가 크게 변함
        [Tooltip("Enemy HP multiplier applied per wave (1.12 = +12% each wave).")]
        public float hpGrowth = 1.12f;

        // 배열 1칸 = 1웨이브. 형식: "slime:8, bat:6"
        [Tooltip("One line per wave, e.g. \"slime:8, bat:6\". Enemies: slime, bat, golem, shield")]
        public string[] waves;

        public int WaveCount { get { return waves != null ? waves.Length : 0; } }

        // index는 0부터. 형식이 틀린 항목은 로그 없이 건너뛰므로 적이 안 나오면 waves 오타부터 확인
        // 적 이름은 소문자로 변환만 하고 유효한 종류인지는 검사하지 않음
        public List<WaveGroup> ParseWave(int index)
        {
            var list = new List<WaveGroup>();
            if (waves == null || index < 0 || index >= waves.Length || string.IsNullOrEmpty(waves[index])) return list;
            foreach (var part in waves[index].Split(','))
            {
                var kv = part.Split(':');
                if (kv.Length != 2) continue;
                int n;
                if (!int.TryParse(kv[1].Trim(), out n) || n <= 0) continue;
                list.Add(new WaveGroup { enemy = kv[0].Trim().ToLowerInvariant(), count = n });
            }
            return list;
        }

        /// <summary>스테이지에 등장하는 적 종류 (첫 등장 순).</summary>
        // 호출할 때마다 전체 웨이브를 다시 파싱함. 매 프레임 호출 금지
        public List<string> EnemyTypes()
        {
            var result = new List<string>();
            for (int i = 0; i < WaveCount; i++)
                foreach (var g in ParseWave(i))
                    if (!result.Contains(g.enemy)) result.Add(g.enemy);
            return result;
        }

        // UI 표시명. 적 추가 시 여기도 추가 (누락되면 영문 키가 그대로 노출됨)
        public static string EnemyName(string type)
        {
            switch (type)
            {
                case "slime": return "슬라임";
                case "bat": return "박쥐";
                case "golem": return "골렘";
                case "shield": return "방패병";
                default: return type;
            }
        }
    }
}