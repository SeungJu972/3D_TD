# Low Poly TD 에셋 (Floating Bastion)

## 설치
1. Unity에서 `Assets > Import Package > Custom Package...`로 `LowPolyTD.unitypackage`를 가져옵니다.
2. 스크립트 컴파일이 끝나면 프리팹이 자동으로 생성됩니다. (`Assets/LowPolyTD/Prefabs`)
   - 자동 생성이 안 됐다면 메뉴 `Tools > Low Poly TD > Generate Assets`를 누르세요.
3. `Tools > Low Poly TD > Create Showcase In Scene`을 누르면 모든 모델이 씬에 한 줄로 배치됩니다.

URP, HDRP, Built-in 렌더 파이프라인을 자동으로 감지해 맞는 셰이더로 머티리얼을 만듭니다.
다른 파이프라인으로 바꾼 뒤에는 `Generate Assets`를 다시 누르면 됩니다.

## 들어 있는 것
| 분류 | 프리팹 |
| --- | --- |
| Towers | CannonTower, LaserTower, SlowTower, BuffTower, AntiAirTower |
| Enemies | Slime, Bat, Golem, ShieldBearer |
| Tiles | TileGround, TileHighGround, TilePath, PropRock, PropTree |

- 단위: 1 = 1m. 타일은 1×1m, 타워는 타일 한 칸 안에 들어갑니다.
- 피벗: 루트는 바닥 중앙(박쥐는 몸통 중앙). 모든 모델의 앞쪽은 +Z입니다.
- 타일 윗면 높이: TileGround 0.3m, TileHighGround 0.8m, TilePath 0.2m.
- 루트마다 BoxCollider가 붙어 있어 레이캐스트로 클릭·배치 판정을 할 수 있습니다.

## 계층 구조
- 캐논: `Base > Turret(Y축 회전) > Barrel(X축 기울기) > FirePoint`
- 대공: `Base > Turret > Launcher > FirePoint`
- 레이저/슬로우/버프: `Base > Crystal / Emitter / Rune > FirePoint`
- 골렘·방패병: `Body > LegL, LegR, ArmL, ArmR / Shield, Spear`
- 박쥐: `Body > WingL, WingR`

## 스크립트
- `TowerTurret`: `target`에 적 Transform을 넣으면 포탑과 포신이 조준합니다. `IsAimed()`로 발사 시점을 판단하세요.
- `LowPolyAnimator`: 크리스탈 회전, 슬라임 점프, 날갯짓, 걷기 같은 대기 애니메이션입니다. 이동 코드에서 `speedMultiplier`를 조절하면 멈추거나 빨라집니다.

## 수정하기
모델 데이터는 `Data/lowpoly_models.json`에 있습니다. 메쉬를 다시 만들 때는 `Generate Assets`를 누르세요.
씬에 배치한 프리팹 인스턴스는 그대로 유지됩니다.
