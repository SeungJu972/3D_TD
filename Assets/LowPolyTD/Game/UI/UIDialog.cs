using UnityEngine;
using UnityEngine.UI;

namespace LowPolyTD.Game
{
    /// <summary>
    /// 확인 / 취소 대화상자. 뒤의 어두운 배경이 다른 UI 클릭을 막음.
    /// ESC 처리는 여기에 없음. 각 화면의 Update()에서 IsOpen을 확인하고 Cancel()을 호출할 것.
    /// </summary>
    // 필드명을 바꾸면 프리팹의 참조 연결이 끊김
    public class UIDialog : MonoBehaviour
    {
        public Text message;
        public Button okButton;
        public Button cancelButton;

        System.Action onOk, onCancel;
        bool wired;

        public bool IsOpen { get { return gameObject.activeSelf; } }

        // 비활성 상태로 시작해 Awake 시점이 늦으므로, 첫 Show()에서 한 번만 버튼 연결
        void Wire()
        {
            if (wired) return;
            wired = true;
            UIKit.OnClick(okButton, () =>
            {
                // Hide()가 콜백을 비우므로 먼저 복사. 닫은 뒤 실행해야 콜백 안에서 다시 Show()해도 닫히지 않음
                var action = onOk;
                Hide();
                if (action != null) action();
            });
            UIKit.OnClick(cancelButton, Cancel);
        }

        // 이미 열려 있으면 문구와 콜백을 덮어씀 (이전 onCancel은 호출되지 않음). 취소 버튼 문구는 프리팹 값 고정
        public void Show(string text, string okLabel, System.Action ok, System.Action cancel = null)
        {
            Wire();
            if (message != null) message.text = text;
            UIKit.SetText(okButton, okLabel);
            onOk = ok;
            onCancel = cancel;
            gameObject.SetActive(true);
            transform.SetAsLastSibling(); // 같은 부모 안에서 맨 앞에 표시
        }

        // 사용자 취소 (취소 버튼, ESC). onCancel 호출
        public void Cancel()
        {
            var action = onCancel;
            Hide();
            if (action != null) action();
        }

        // 코드에서 강제로 닫을 때 사용. 콜백은 호출하지 않음
        public void Hide()
        {
            onOk = null;
            onCancel = null;
            gameObject.SetActive(false);
        }

        /// <summary>숨겨진 상태의 대화상자 생성. <paramref name="parent"/>는 캔버스 루트.</summary>
        // 프리팹 생성용. 이미 만들어진 프리팹에는 반영 안 됨
        public static UIDialog Build(string name, Transform parent, float width)
        {
            GameObject root;
            var panel = UIKit.NewModal(name, parent, width, out root);
            var d = root.AddComponent<UIDialog>();
            d.message = UIKit.NewLabel("Message", panel, "확인 메시지를\n여기에 보여 줘요.", 16, TextAnchor.MiddleCenter, UIKit.TextColor);
            UIKit.Height(d.message, 74f);

            var row = UIKit.NewNode("Buttons", panel);
            UIKit.HStack(row.gameObject, 20f, new RectOffset(10, 10, 4, 0), true);
            UIKit.Height(row, 48f);
            d.okButton = UIKit.NewButton("OkButton", row, "확인", UIButtonStyle.Primary);
            d.cancelButton = UIKit.NewButton("CancelButton", row, "취소", UIButtonStyle.Normal);

            root.SetActive(false);
            return d;
        }
    }
}