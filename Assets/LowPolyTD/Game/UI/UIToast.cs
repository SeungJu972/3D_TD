using UnityEngine;
using UnityEngine.UI;

namespace LowPolyTD.Game
{
    /// <summary>화면 상단에 잠깐 떴다 사라지는 안내 문구. unscaled 시간 기준이라 일시정지, 배속의 영향을 받지 않음.</summary>
    // 필드명을 바꾸면 프리팹의 참조 연결이 끊김
    public class UIToast : MonoBehaviour
    {
        public Text text;
        float until;

        // 큐 없음. 표시 중에 다시 호출하면 문구와 시간을 덮어씀
        // UIDialog와 달리 맨 앞으로 옮기지 않으므로 열려 있는 팝업 뒤에 가려질 수 있음
        public void Show(string message, float seconds)
        {
            if (text != null) text.text = message;
            until = Time.unscaledTime + seconds;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (Time.unscaledTime >= until) gameObject.SetActive(false);
        }

        /// <summary>상단 중앙, 위쪽 끝에서 <paramref name="top"/>만큼 아래에 배치. 숨김 상태로 시작.</summary>
        // 프리팹 생성용. 이미 만들어진 프리팹에는 반영 안 됨
        public static UIToast Build(Transform parent, float top)
        {
            // 클릭을 막지 않음 (blocksClicks = false). 토스트가 떠 있어도 뒤쪽 월드 클릭 가능
            var bg = UIKit.NewPanel("Toast", parent, UIKit.PanelColor, false);
            UIKit.Anchor(bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -top), new Vector2(300f, 36f));
            UIKit.HStack(bg.gameObject, 0f, new RectOffset(16, 16, 8, 8), false);
            // 배경은 글자 길이에 맞춰 늘어남. 자동 줄바꿈이 없으니 긴 문구는 \n으로 나눌 것
            var fit = bg.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var toast = bg.gameObject.AddComponent<UIToast>();
            toast.text = UIKit.NewLabel("Text", bg.transform, "안내 메시지", 15, TextAnchor.MiddleCenter, UIKit.TextColor);
            toast.text.horizontalOverflow = HorizontalWrapMode.Overflow;
            bg.gameObject.SetActive(false);
            return toast;
        }
    }
}