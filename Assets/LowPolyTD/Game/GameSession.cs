using UnityEngine;
using UnityEngine.SceneManagement;

namespace LowPolyTD.Game
{
    /// <summary>씬 간 스테이지 전달 및 화면 전환. static이라 앱 종료 시 초기화됨.</summary>
    public static class GameSession
    {
        // 씬 파일명과 일치해야 함. TDProjectSetup도 이 값으로 씬 경로를 만듦
        public const string TitleScene = "Title";
        public const string SelectScene = "StageSelect";
        public const string GameScene = "Game";

        /// <summary>현재 또는 마지막 스테이지. Game 씬을 직접 실행하면 null이므로 사용처에서 체크 필요.</summary>
        public static StageData Stage;
        /// <summary>true면 중간 저장 로드, false면 새로 시작.</summary>
        public static bool Resume;

        // 일시정지/배속 상태로 넘어올 수 있어 씬 전환 시 timeScale을 항상 1로 복구
        public static void GoTitle()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(TitleScene);
        }

        public static void GoSelect()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SelectScene);
        }

        // Game 씬 진입은 이 메서드로만. LoadScene을 직접 부르면 Stage/Resume에 이전 값이 남음
        public static void Play(StageData stage, bool resume)
        {
            Stage = stage;
            Resume = resume;
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameScene);
        }
    }
}