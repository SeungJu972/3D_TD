using UnityEngine;

namespace LowPolyTD.Game
{
    /// <summary>
    /// 화면 공용 텍스트 포맷 유틸. 이름과 달리 UI 코드는 없음.
    /// 실제 UI는 uGUI 기반: UI/UIKit.cs, Assets/LowPolyTD/UI 프리팹 참고.
    /// </summary>
    public static class TDGui
    {
        // 폰트에 ★☆ 글리프가 있어야 함. 폰트 교체 시 확인
        // max 기본값 3은 TDGame.EndGame()의 별 계산과 맞춘 값
        public static string Stars(int filled, int max = 3)
        {
            var sb = new System.Text.StringBuilder(max);
            for (int i = 0; i < max; i++) sb.Append(i < filled ? '★' : '☆');
            return sb.ToString();
        }

        // mm:ss 형식. 시간 단위가 없어 1시간을 넘으면 60:00, 61:00으로 이어짐. 음수는 00:00
        public static string FormatTime(float seconds)
        {
            int t = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
        }
    }
}