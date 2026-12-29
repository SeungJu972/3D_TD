using UnityEngine;

namespace LowPolyTD.Game
{
    /// <summary>전체 화면 공용 프리팹/머티리얼 참조. TDProjectSetup이 Assets/LowPolyTD/GameAssets.asset으로 생성.</summary>
    // Build Scenes / Rebuild UI Prefabs 실행 시 전 필드 재할당. 인스펙터에서 바꾼 참조는 원복되므로
    // 영구 변경은 TDProjectSetup.CreateOrUpdateGameAssets()에서 할 것. 필드 추가 시에도 같이 수정
    [CreateAssetMenu(menuName = "Low Poly TD/Game Assets", fileName = "GameAssets")]
    public class TDAssets : ScriptableObject
    {
        [Header("Towers")]
        public GameObject cannonTower;
        public GameObject laserTower;
        public GameObject slowTower;
        public GameObject buffTower;
        public GameObject antiAirTower;

        // 적 추가 시 EnemyPrefab(), StageData.EnemyName()도 같이 수정
        [Header("Enemies")]
        public GameObject slime;
        public GameObject bat;
        public GameObject golem;
        public GameObject shieldBearer;

        [Header("Tiles and props")]
        public GameObject tileGround;
        public GameObject tileHigh;
        public GameObject tilePath;
        public GameObject propRock;
        public GameObject propTree;

        // 모델과 같은 머티리얼 에셋(Materials/LP_*)을 공유. 색을 바꾸면 해당 모델 색도 같이 바뀜
        [Header("Materials")]
        public Material stoneMat;
        public Material stoneDarkMat;
        public Material goldMat;
        public Material bannerMat;
        public Material crystalMat;
        public Material iceMat;
        // 아래 3개는 필드명과 에셋명이 다름: ok = LP_SlimeGreen, bad = LP_Missile, white = LP_Ivory
        public Material okMat;
        public Material badMat;
        public Material whiteMat;

        // type은 StageData.waves의 적 이름(소문자). 방패병 키는 "shield"
        // 모르는 이름은 로그 없이 슬라임 반환. waves에 오타가 있으면 슬라임 모델로 나올 수 있음
        public GameObject EnemyPrefab(string type)
        {
            switch (type)
            {
                case "slime": return slime;
                case "bat": return bat;
                case "golem": return golem;
                case "shield": return shieldBearer;
                default: return slime;
            }
        }
    }
}