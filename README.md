# Floating Bastion TD (Unity 프로젝트)

탑뷰를 살짝 기울인(60°) 시점의 3D 타워 디펜스입니다.
화면은 **시작 화면 → 스테이지 선택 → 인게임** 세 개의 씬으로 나뉘어 있고, 스테이지마다 기록과 중간 저장이 따로 관리됩니다.

## 실행 방법
1. 압축을 풉니다. (경로에 한글이 없는 곳을 권장합니다. 예: `C:\Unity\FloatingBastionTD`)
2. Unity Hub → **Add** (또는 Open) → 이 폴더(`FloatingBastionTD`)를 선택합니다.
3. 에디터 버전을 고르라는 창이 뜨면, 설치된 **Unity 2021.3 이상** 아무 버전(Unity 6 포함)을 고르세요.
4. 첫 실행 때 1~2분 동안 자동 설정이 진행됩니다.
   - 로우폴리 모델 14종의 메쉬, 머티리얼, 프리팹 생성 (`Assets/LowPolyTD/Prefabs`)
   - 스테이지 데이터 4개 생성 (`Assets/LowPolyTD/Stages`)
   - UI 프리팹 3개 생성: `TitleUI`, `StageSelectUI`, `GameHUD` (`Assets/LowPolyTD/UI`)
   - 씬 3개 생성 후 Build Settings 등록: `Title`, `StageSelect`, `Game` (`Assets/Scenes`)
   - `Title` 씬 열기
5. **▶ Play**를 누르면 시작 화면부터 실행됩니다. 메뉴 `Tools > Low Poly TD > Play From Title`도 같은 동작입니다.
   - 씬이 자동으로 안 만들어졌다면 `Tools > Low Poly TD > Build Scenes`를 누르세요.

## 화면 구성
| 씬 | 스크립트 | UI 프리팹 | 내용 |
| --- | --- | --- | --- |
| Title | `TitleScreen` | `TitleUI` | 회전하는 디오라마 배경, 이어하기 / 스테이지 선택 / 기록 초기화 / 종료, 전체 클리어 수와 별 |
| StageSelect | `StageSelectScreen` | `StageSelectUI` | 스테이지 카드(잠금, 별, 최고 웨이브, 저장 여부), 선택한 맵 3D 미리보기(저장된 타워 포함), 시작 / 이어하기 / 새로 시작 / 저장 삭제 |
| Game | `TDGame` | `GameHUD` | 인게임 상단 바, 타워 상점, 적 체력바, 일시정지 메뉴, 결과 화면 |

## UI 수정하기 (uGUI)
UI는 Unity 기본 UI(uGUI, Canvas)로 되어 있고, 화면마다 프리팹 하나입니다. 코드를 고치지 않고 에디터에서 바로 바꿀 수 있습니다.

- **미리 보기**: 씬을 열면 ▶ Play를 누르지 않아도 **Game 뷰**에 UI가 보입니다. Scene 뷰에서는 상단의 **2D** 버튼을 켜고 Canvas를 더블클릭하면 편합니다.
- **고치는 곳**: `Assets/LowPolyTD/UI`의 프리팹을 더블클릭(프리팹 모드)해서 위치, 크기, 색, 글자 크기, 문구를 바꾸고 저장하세요. 씬 3개에 바로 반영됩니다.
  - 씬의 Hierarchy에서 바꿨다면 Inspector 위쪽 **Overrides > Apply All**로 프리팹에 반영하세요.
- **숨겨진 패널**: 일시정지 메뉴(`PauseMenu`), 결과(`ResultPanel`), 확인 창(`…Dialog`), 안내 메시지(`Toast`), 체력바 원본(`HealthBars/HealthBar`)은 꺼진 상태로 저장돼 있습니다. 보고 싶으면 Hierarchy에서 체크박스를 켜고, 수정 후 다시 꺼 두세요. (게임 중에는 코드가 켜고 끕니다.)
- **목록 항목**: 스테이지 카드와 타워 카드는 첫 번째 카드를 복사해서 개수를 맞춥니다. 첫 번째 카드의 모양을 바꾸면 나머지도 같은 모양이 됩니다.
- **지키면 되는 것**: 루트의 `TitleView` / `StageSelectView` / `GameHUDView` 컴포넌트가 버튼과 텍스트를 참조합니다. 오브젝트를 지웠다면 Inspector에서 새 오브젝트를 다시 연결하세요. 이름이 `Fill`인 체력바 자식은 이름을 바꾸지 마세요.
- **글꼴**: Unity 기본 글꼴을 쓰고, 한글은 운영체제 글꼴로 표시됩니다. 원하는 글꼴(.ttf)을 프로젝트에 넣고 Text 컴포넌트의 Font에 지정하면 바뀝니다.
- **처음 모양으로 되돌리기**: `Tools > Low Poly TD > Rebuild UI Prefabs` (직접 고친 내용은 사라집니다).
- 버튼 동작(무엇을 누르면 무엇을 하는지)은 각 화면 스크립트의 `SetupUI()`에 있습니다.

## 저장 규칙 (스테이지별로 분리)
- **스테이지 기록**: 클리어 여부, 별(남은 체력 90% 이상 ★3, 50% 이상 ★2, 그 밖 ★1), 최고 웨이브, 플레이 횟수. 이전 스테이지를 클리어하면 다음 스테이지가 열립니다.
- **중간 저장**: 스테이지마다 하나씩. 웨이브 번호, 골드, 요새 체력, 설치한 타워, 처치 수, 플레이 시간을 저장합니다.
  - 웨이브를 막을 때마다 **자동 저장**됩니다.
  - 일시정지(Esc) → **저장하고 스테이지 선택으로 / 저장하고 타이틀로**. 전투 중에 저장하면 그 웨이브가 시작되기 직전 상태로 기록됩니다.
  - **저장하지 않고 나가기**: 마지막 자동 저장은 그대로 남습니다.
  - 패배하면 **마지막 저장에서 이어하기**를 고를 수 있습니다. 클리어하면 그 스테이지의 중간 저장은 지워집니다.
- 저장 위치: `Application.persistentDataPath` (`progress.json`, `run_stage1.json` …). 메뉴 `Tools > Low Poly TD > Open Save Folder`로 열 수 있고, `Reset Save Data`로 지울 수 있습니다.

## 스테이지
| 스테이지 | 웨이브 | 특징 |
| --- | --- | --- |
| 1. 초원 입구 | 6 | 기본 흐름 익히기, 후반 박쥐 |
| 2. 바위 협곡 | 8 | 크게 꺾이는 길, 골렘 등장 |
| 3. 고원 요새 | 9 | 고지대 많음, 방패병 등장 |
| 4. 하늘 성채 | 10 | 긴 S자 길, 대규모 박쥐 떼 |

스테이지는 `Assets/LowPolyTD/Stages`의 에셋을 인스펙터에서 바로 고칠 수 있습니다. 경로(path), 고지대, 나무·바위 위치, 시작 골드, 웨이브(`slime:8, bat:6` 형식)를 바꾸면 됩니다.
새 스테이지는 `Create > Low Poly TD > Stage`로 만들고, 이름 순으로 정렬되니 `stage5`처럼 이름을 붙인 뒤 `Build Scenes`를 다시 누르세요.

## 인게임 조작
| 입력 | 동작 |
| --- | --- |
| 빈 땅 클릭 | 선택한 타워 설치 (준비 단계에서만) |
| 설치한 타워 클릭 | 판매 (비용의 70% 환급) |
| 1 ~ 5 | 타워 선택 (캐논, 레이저, 슬로우, 버프, 대공) |
| Space | 다음 웨이브 시작 |
| Esc | 일시정지 메뉴 |

## 파일 구성
- `Assets/LowPolyTD/Game/`
  - `TitleScreen.cs`, `StageSelectScreen.cs`, `TDGame.cs`: 화면 세 개
  - `StageData.cs`, `StageDefaults.cs`: 스테이지 데이터와 기본 스테이지 4개
  - `SaveSystem.cs`: 스테이지별 기록과 중간 저장 (JSON)
  - `GameSession.cs`: 씬 전환과 선택한 스테이지 전달
  - `StageMap.cs`: 맵 생성, 칸 계산, 카메라 맞춤
  - `TDGui.cs`, `TDUtil.cs`, `TDAssets.cs`: 별·시간 문자열, 공용 함수, 프리팹·머티리얼 참조
  - `UI/UIKit.cs`: uGUI 오브젝트 생성(Canvas, 패널, 버튼, 레이아웃)과 색 팔레트, 클릭 연결
  - `UI/TitleView.cs`, `UI/StageSelectView.cs`, `UI/GameHUDView.cs`: 화면별 UI 참조와 기본 모양(`Build()`)
  - `UI/UIDialog.cs`, `UI/UIToast.cs`, `UI/UICard.cs`: 확인 창, 안내 메시지, 카드 버튼
- `Assets/LowPolyTD/UI/`: UI 프리팹 3개 (첫 실행 때 생성)
- `Assets/LowPolyTD/Editor/`: 첫 실행 자동 설정(`TDProjectSetup`), 모델 생성(`LowPolyTDGenerator`)
- `Assets/LowPolyTD/Scripts/`: `TowerTurret`(조준), `LowPolyAnimator`(대기 애니메이션)
