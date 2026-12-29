using UnityEngine;
using UnityEngine.UI;

namespace LowPolyTD.Game
{
    /// <summary>카드형 버튼 (스테이지 목록, 타워 상점). 참조 보관용이고 로직은 없음. 생성은 UIKit.NewCard().</summary>
    // 필드명을 바꾸면 프리팹의 참조 연결이 끊김
    public class UICard : MonoBehaviour
    {
        public Button button;
        // 이름, 상태, 가격을 리치 텍스트로 한 번에 넣음. Rich Text 옵션을 끄면 태그가 그대로 보임
        public Text label;
    }
}