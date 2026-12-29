using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LowPolyTD.Game
{
    [Serializable]
    // JsonUtility 직렬화라 필드명 = JSON 키. 이름을 바꾸면 기존 세이브 값이 유실됨 (이하 저장 클래스 공통)
    public class StageResult
    {
        public string stageId;
        public bool cleared;
        public int stars;
        public int bestWave;
        // 시작 횟수가 아니라 결과 기록(RecordResult) 횟수
        public int plays;
    }

    [Serializable]
    public class ProgressData
    {
        public List<StageResult> results = new List<StageResult>();
        public string lastStageId;
    }

    [Serializable]
    public class TowerSave
    {
        // 타워 종류를 int로 저장. 값 매핑이 바뀌면 기존 세이브와 어긋남
        public int kind;
        public int x;
        public int y;
    }

    /// <summary>스테이지 진행 중 저장. 웨이브 사이 건설 단계에서만 저장하므로 전투 중 상태는 없음.</summary>
    [Serializable]
    public class RunSave
    {
        public string stageId;
        public int wave;
        public int gold;
        public int lives;
        public int kills;
        public float playTime;
        // 표시용 문자열 (MM-dd HH:mm). 연도가 없어 정렬/비교에는 쓰지 말 것
        public string savedAt;
        public List<TowerSave> towers = new List<TowerSave>();
    }

    /// <summary>
    /// 저장 위치: Application.persistentDataPath (JSON, 암호화 없음)
    ///   progress.json        전체 스테이지 결과 (클리어, 별, 최고 웨이브)
    ///   run_&lt;stageId&gt;.json   스테이지별 중간 저장 1개
    /// </summary>
    public static class SaveSystem
    {
        // 최초 접근 시 1회만 로드. 실행 중 파일을 직접 고쳐도 반영 안 됨
        static ProgressData cache;

        static string Dir { get { return Application.persistentDataPath; } }
        static string ProgressPath { get { return Path.Combine(Dir, "progress.json"); } }
        // stageId가 그대로 파일명. ID를 바꾸면 기존 세이브와 연결이 끊김
        static string RunPath(string stageId) { return Path.Combine(Dir, "run_" + stageId + ".json"); }

        public static ProgressData Progress
        {
            get
            {
                // 파일이 깨져 로드에 실패해도 빈 데이터로 진행하고, 다음 저장 때 원본을 덮어씀
                if (cache == null) cache = Load<ProgressData>(ProgressPath) ?? new ProgressData();
                if (cache.results == null) cache.results = new List<StageResult>();
                return cache;
            }
        }

        // 기록이 없으면 null
        public static StageResult GetResult(string stageId)
        {
            foreach (var r in Progress.results)
                if (r.stageId == stageId) return r;
            return null;
        }

        // bestWave는 실패해도 갱신, stars는 클리어 시에만 갱신. 둘 다 최고 기록 유지
        // 중간 저장은 지우지 않으므로 필요하면 호출부에서 DeleteRun 처리
        public static void RecordResult(string stageId, bool cleared, int stars, int waveReached)
        {
            var r = GetResult(stageId);
            if (r == null)
            {
                r = new StageResult { stageId = stageId };
                Progress.results.Add(r);
            }
            r.plays++;
            r.bestWave = Mathf.Max(r.bestWave, waveReached);
            if (cleared)
            {
                r.cleared = true;
                r.stars = Mathf.Max(r.stars, stars);
            }
            Progress.lastStageId = stageId;
            Write(ProgressPath, Progress);
        }

        // 파일 존재 여부만 확인. 깨진 파일이어도 true
        public static bool HasRun(string stageId)
        {
            return File.Exists(RunPath(stageId));
        }

        // 파일이 없거나 읽기 실패 시 null. HasRun이 true여도 null 체크 필요
        public static RunSave LoadRun(string stageId)
        {
            return Load<RunSave>(RunPath(stageId));
        }

        // 스테이지당 슬롯 1개, 덮어쓰기. lastStageId도 함께 갱신
        public static void SaveRun(RunSave run)
        {
            run.savedAt = DateTime.Now.ToString("MM-dd HH:mm");
            Write(RunPath(run.stageId), run);
            Progress.lastStageId = run.stageId;
            Write(ProgressPath, Progress);
        }

        public static void DeleteRun(string stageId)
        {
            try
            {
                string path = RunPath(stageId);
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[LowPolyTD] Could not delete save: " + e.Message);
            }
        }

        public static void ResetAll()
        {
            try
            {
                if (File.Exists(ProgressPath)) File.Delete(ProgressPath);
                if (Directory.Exists(Dir))
                    foreach (var f in Directory.GetFiles(Dir, "run_*.json")) File.Delete(f);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[LowPolyTD] Could not reset saves: " + e.Message);
            }
            cache = new ProgressData();
        }

        // 예외는 경고 로그만 남기고 null 반환
        static T Load<T>(string path) where T : class
        {
            try
            {
                if (!File.Exists(path)) return null;
                return JsonUtility.FromJson<T>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[LowPolyTD] Could not read " + path + ": " + e.Message);
                return null;
            }
        }

        // 실패해도 경고 로그만 남기므로 호출부는 저장 실패를 알 수 없음
        // 임시 파일 없이 바로 덮어써서, 쓰는 중 강제 종료되면 파일이 깨질 수 있음
        static void Write(string path, object data)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(path, JsonUtility.ToJson(data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[LowPolyTD] Could not write " + path + ": " + e.Message);
            }
        }
    }
}