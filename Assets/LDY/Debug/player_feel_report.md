# 플레이어 조작감 개편 보고 (2026-12-01, LDY)

기준: 1칸 = 1유닛, 플레이어 키 약 0.86칸, FixedUpdate 0.02초, Physics2D 중력 -9.81.

## 1. 조사

### 1-1. 미병합 작업
`origin/JJB`, `HTY`, `HES`, `KBG`, `main`, `base` 모두 HEAD(LDY)에 포함됨. 지빈의 미병합 플레이어 작업 없음 → 진행.

### 1-2. 플레이어 프리팹과 스크립트
최종 프리팹: `Assets/prefab/PlayerMerged.prefab` (17개 스테이지 씬이 사용). 복제체: `Assets/prefab/PlayerCopy.prefab`.

| 스크립트 | 역할 | 외부에서 쓰는 public 멤버 → 사용처 |
|---|---|---|
| JJBPlayer | 입력 이벤트 연결, FixedUpdate에서 점프·이동 호출 | `enabled` → JJBControlGate(잠금·정지) |
| JJBPlayerInput | Input System `PlayerInput`(SendMessages) 수신 | `MoveDir`, `IsJumpHold`, `On*Pressed` → JJBPlayer, JjbAbsorbTargetSource |
| JJBPlayerMovement | 수평 이동 | `Rb`, `Move(float)`, `SetPlay(bool)` → CopyPlayer_HTY / `IsPlayObj` → MovementControlTargetSource(HUD) |
| JJBPlayerJump | 점프·중력·땅 판정 | `IsGrounded` → JJBPlayerMotionSource(애니), WindowSideWalls / `enabled` → JJBControlGate(점프 차단) / 직렬화 `groundLayer`·`groundCheck` → PlayerValidator·PlayerProbe |
| PlayerBlockFollow | MovingBlock 위에서 부모 붙이기 | **어떤 프리팹·씬에도 붙어 있지 않음(현재 비활성)** |
| JJBPlayerAbsorb/Interact/Gimmick/Renderer | 흡수·상호작용·스킬·좌우 반전 | 이번 변경과 무관 |

### 1-3. 입력·물리 설정
- 입력: Input System 전용(activeInputHandler=1), `PlayerInput` + `InputSystem_Actions`의 Player 맵. F2는 다른 곳에서 안 씀.
- Rigidbody2D: Dynamic, 질량 1, gravityScale은 코드가 매 프레임 덮어씀, **보간 Extrapolate**, 충돌 감지 Continuous, 회전 고정.
- 콜라이더: CapsuleCollider2D 세로, 크기 0.872×1.072, 오프셋(-0.009, 0.527). 아래 반구 반지름 0.436, 직선 구간은 0.19뿐.
- 머티리얼: Rigidbody2D에 `JJB/JJBPM2D`(마찰 0, 반발 0, 마찰 결합 Mean). 콜라이더는 머티리얼이 없어 이것을 물려받음 → **마찰 0은 이미 적용 중**, 벽 붙음 원인 아님.
- 기존 땅 판정: GroundCheck(로컬 y -0.13)에서 `OverlapBox(0.5×0.25)`를 Ground(6) 레이어로만 검사 + `vy ≤ 0.01`.

### 1-4. 기존 값 (전)

| 항목 | 프리팹 기본값 (1-2 ~ 3-6) | 1-1 씬 오버라이드 |
|---|---|---|
| 최대 속도 | 5 칸/초 | **8** 칸/초 |
| 가속·감속 | 즉시 대입(0초) | 즉시 |
| 공중 조작 | 땅과 동일(즉시) | 동일 |
| 점프 | AddForce 임펄스 12 → v0 12 | 동일 |
| 중력 | 스케일 3 → 29.4 | 스케일 2 → 19.6 |
| 하강 중력 | ×2.5 → 73.6 | ×3 → 58.9 |
| 최대 낙하 | 15 (필드만 있고 **코드에서 적용 안 됨**) | 동일 |
| 코요테 / 버퍼 | 0.12 / 0.12초 | 0.08 / 0.08초 |
| 가변 점프 | 상승 0.3초 안에 떼면 속도 ×0.3 | 동일 |
| 최고점 중력 약화 | 없음 | 없음 |
| **점프 높이** | **2.45칸** (키의 2.8배) | **3.67칸** (키의 4.3배) |
| 최고점까지 | 0.41초 | 0.61초 |
| 최고 속도까지 | 0초 | 0초 |
| 평지 점프 거리 | 약 3.3칸 | 약 7.7칸 |

1-1의 플레이어 인스턴스에는 지금은 없는 필드(jumpSpeed, maxJumpSpeed, groundAcceleration 등) 오버라이드도 남아 있음(이미 무시되던 값).

### 1-5. 땅 판정·오브젝트 레이어 (증상 1: 오브젝트 위에서 fall)

| 프리팹 (원본) | 레이어 | 콜라이더 | LDY Variant | Variant 레이어 |
|---|---|---|---|---|
| Main/Obj/Box | Ground | 1×1, Dynamic(중력 0, 질량 1000) | BoxStage1_LDY, BoxStage3_LDY | Ground(상속) |
| Main/Obj/BoxStage2 | **Default** | 0.35×0.4, Dynamic(회전 자유) | BoxStage2_LDY (1×1로 변경) | **Default** |
| HES/StandardDoor | **Default** | 1×1 고체 | DoorStage2_LDY, ButtonDoorStage3_LDY | **Default** |
| HES/SwitchToInvisibleDoor | **Default** | 1×1 고체 | SignalBlockStage1/2/3_LDY | **Default** |
| HES/Elevator (platform) | **Default** | 1×1 고체 | ElevatorStage2_LDY | **Default** |
| Main/Obj/LongPressButton | **Default** | 0.95×0.325 고체 | – | – |
| Main/Obj/NormalButton, LDY BoxButton | Default | 트리거 | BoxButtonStage2/3_LDY | 트리거 |
| Main/Obj/RotateBlock, FallingBlock, Guillotine | **Default** | 고체 | – | – |
| Main/Obj/Glass, HES/Glass | **Default** | 1×1 고체 | Stage1_Glass | Ground(오버라이드) |
| Main/Obj/MovingPlatformH/V | Ground | 1×0.25, 단방향 이펙터 | – | – |
| OpacityBlock, CuttingBlock, DarkOnlyBlock_LDY | Ground | 고체 | DarkOnlyBlockStage3_LDY | Ground |
| LDY Piston_LDY (머리) | 빌더가 Ground로 설정 | – | **프리팹이 아직 생성 안 됨** | – |

원인: 문·신호 블록·엘리베이터·유리·BoxStage2 등 고체 오브젝트 대부분이 Default 레이어라, Ground만 보는 기존 판정에서 땅이 아니었음.
조치: 레이어는 바꾸지 않음. 밟을 수 있는 레이어 마스크(Default·Ground·Desk·Object·Gimmick)를 `PlayerMoveSettings`에 두고 접촉 법선으로 판정 → **원본·Variant 프리팹 수정 불필요**.

### 1-6. 옆면에서 뜨는 원인 (증상 2)
- 원인: 캡슐 아래 반구(반지름 0.436)가 발보다 0.436 이하로 높은 모서리에 닿으면 접촉 법선이 위를 향함(0.3 높이 모서리면 약 (-0.95, 0.30)). 매 FixedUpdate 수평 속도를 다시 넣기 때문에 물리 솔버가 이를 위쪽 속도로 바꿔 몸이 들림.
- 재현 조건: 발 높이보다 0~0.43칸 높은 모서리로 걸어 들어갈 때. 예: LongPressButton(0.325), 움직이는 발판 옆면(0.25, 단방향 이펙터는 위쪽 160° 안의 법선만 살리는데 모서리 접촉이 여기에 들어감), RotateBlock(0.2), FallingBlock(0.1), 피스톤 머리, 바닥보다 조금 높게 놓인 상자.
- 배제: 마찰(이미 0). Box는 질량 1000·중력 0·회전 고정이라 반작용 미미. BoxStage2_LDY는 회전이 자유라 밀면 기울 가능성은 남음(질량 1000이라 작음).
- 플레이로 직접 재현은 못 함. 같은 조건을 물리 테스트(`Cause_CapsuleClimbsLowCornerWithoutGuard`)로 재현하도록 만듦.

## 2. 바꾼 파일

| 파일 | 역할 |
|---|---|
| `LDY/Script/PlayerMotion/Core/` (asmdef `LDY.PlayerMotion.Core`, 엔진 비의존) | |
| ├ MotionTuning | 값 묶음과 기본값 |
| ├ JumpPhysics | 높이·시간 ↔ 중력·속도 계산기, 고정 스텝 보정, 최고점 보너스 |
| ├ HorizontalMotor | 수평 가속·감속·공중 배율 |
| ├ JumpController | 코요테·버퍼·가변 점프, 점프 직후 0.08초 땅 무시 |
| ├ GravityRule | 하강·최고점 중력 배율, 낙하 속도 제한 |
| └ ContactRules | 땅 법선 판정, 낮은 모서리 막기 판정 |
| `LDY/Script/PlayerMotion/` (asmdef `LDY.PlayerMotion`) | |
| ├ PlayerMoveSettings (SO) | 모든 값 + 밟을 수 있는 마스크. 참조가 없으면 `Resources/PlayerMoveSettings`, 그것도 없으면 기본값 |
| ├ GroundSensor | 접촉점 기반 땅 판정(트리거 제외), 이동 방향 Cast로 낮은 모서리 앞에서 정지 |
| ├ GravityBody | 원하는 중력 → gravityScale, 낙하 제한 |
| ├ MotionReadouts | 조정 창이 현재 조작 중인 플레이어를 찾는 목록 |
| └ MotionTuningOverlay | 에디터·개발 빌드 전용, F2로 표시: 속도·땅 판정 + 슬라이더·되돌리기·SO 저장 |
| `JJB/Script/Player/JJBPlayerMovement` | HorizontalMotor 호출, 옆면 막기. `Move(float)`는 기존처럼 즉시 대입(CopyPlayer용), 매 프레임 이동은 새 `Drive(float)` |
| `JJB/Script/Player/JJBPlayerJump` | GroundSensor·JumpController·GravityBody 호출. 공개 멤버 유지. `groundLayer`는 마스크에 합쳐 계속 사용, `groundCheck`는 검증기·기즈모용으로 유지 |
| `JJB/Script/Player/JJBPlayer` | FixedUpdate에서 `Move` → `Drive` 한 줄 |
| `LDY/Editor/PlayerMotion/PlayerMotionMenu` | 메뉴 2개 |
| `LDY/Tests/EditMode/PlayerMotion/` | 단위 + 물리 테스트 |

동작이 바뀌는 점(의도):
- JJBControlGate는 "JJBPlayerJump.OnDisable이 점프 요청을 지운다"에 기대고 있었지만 그 OnDisable이 없었고, JJBPlayer는 JJBPlayerJump가 꺼져도 Tick을 불러 점프가 막히지 않았음. 이제 꺼져 있으면 새 점프를 시작하지 않고 OnDisable이 요청을 지움(사망·타이틀 창의 점프 차단이 실제로 동작).
- 땅 판정에서 `vy ≤ 0.01` 조건이 빠져, 올라가는 엘리베이터·발판 위에서도 grounded.
- 1-1 씬의 moveSpeed 8 등 오버라이드는 없어진 필드라 무시됨 → 모든 스테이지가 같은 SO 값을 씀.

## 3. 값 (전/후)

| 항목 | 전 (프리팹) | 전 (1-1) | 후 |
|---|---|---|---|
| 최대 속도 | 5 | 8 | 5.5 |
| 최고 속도까지 | 0초 | 0초 | 0.08초 (공중 0.12초) |
| 멈출 때까지 | 0초 | 0초 | 0.05초 (공중 0.08초) |
| 상승 중력 | 29.4 | 19.6 | 43.2 |
| 점프 속도 | 12 | 12 | 15.56 (+0.43 고정 스텝 보정) |
| 하강 중력 | 73.6 | 58.9 | 77.8 (×1.8) |
| 최고점 근처(0 < vy < 1.5) | – | – | ×0.6 |
| 최대 낙하 | 미적용 | 미적용 | 14 |
| 코요테 / 버퍼 | 0.12 / 0.12 | 0.08 / 0.08 | 0.1 / 0.1 |
| 일찍 떼기 | 0.3초 안 ×0.3 | 동일 | 상승 중 언제든 ×0.5 (1회) |
| **점프 높이** | 2.45칸 | 3.67칸 | **2.81칸** (시뮬레이션, 키의 3.3배) |
| **최고점까지** | 0.41초 | 0.61초 | **0.36~0.38초** |
| 평지 점프 거리 | 3.3칸 | 7.7칸 | 약 3.5칸 |

## 4. 1-1 필수 점프 검증 (타일 좌표, 칸 [x, x+1])

Ground 타일맵 천장: y 9~10(x 0~8), y 10~12(x 0~12), y 12 이상(x 0~36). 1행 x 5~39는 가시.
Core 로직으로 궤적을 시뮬레이션해서, 목표 거리에 닿을 때의 발 높이(출발 기준)를 비교함.

| 구간 | 필요 | 후(달리며) | 전(1-1) | 판정 |
|---|---|---|---|---|
| 바닥 → P(4-5,2) | +2 | 최고 2.81 | 3.67 | 통과 |
| P(5) → P(7,4) | 1칸, +2 | 여유 | 여유 | 통과 |
| P(9,4) → P(12,6) | 2칸, +2 (천장 +5) | +2.81 | +2.41 | 통과 |
| P(12,6) → P(15-18,8) | 2칸, +2, **머리 위 천장 +3(x<13)** | 오른쪽 끝(중심 x ≥ 12.7)에서 뛰면 통과 | 여유 | **주의** |
| P(15-18,8) → 세로 발판 x 22~23 | 3칸, 천장 +3 | 도착 시 -2.37 → **발판 윗면이 y 6.6 이하일 때만** | +1.0 (y 10 이하) | **주의(타이밍)** |
| 세로 발판 → P(26-28,5) | 3칸, 천장 +2~4 | 발판 윗면 y 8 근처에서 뛰면 +1.65 | 여유 | **주의(타이밍)** |
| P(28) → RotateBlock → 세로 발판 2개 → P(39-40,12) | 2칸 이하, 발판이 y 14까지 올라감 | 여유 | 여유 | 통과 |

세로 발판(x 22.5) 윗면은 약 y 4.75~10.5를 1.5칸/초로 오가므로(주기 약 7.7초), 낮은 구간(약 2.7초)에 뛰면 넘을 수 있음 → 중단 조건(못 넘음)에는 해당하지 않음.
참고: 다른 스테이지가 쓰던 프리팹 기본값으로는 같은 구간이 -3.32라 새 값보다 더 빡빡했음.

## 5. 테스트 (Test Runner > EditMode, `LDY.PlayerMotion.Tests`)
- JumpPhysicsTests: 2.8칸/0.36초 → 중력 43.21·속도 15.56, 역계산 일치(4케이스), 잘못된 입력 0
- JumpControllerTests: 코요테(1·5틱 허용, 6·10틱 거부), 버퍼(0·5틱 전 입력은 착지 시 점프, 6틱 전은 안 함), 버퍼 소모, 점프 차단·요청 삭제, 점프 직후 땅 무시, 전체 높이 2.8±0.06·최고점 시간, 일찍 떼면 60% 미만, 상승 속도 절반 1회, 최고점 이후 떼기는 영향 없음
- HorizontalMotorTests: 0.08초에 정확히 최고 속도(한 스텝 전은 미달), 0.05초에 정지, 좌우 대칭, 공중 배율, 방향 전환, 최고 속도 초과 없음
- MotionRuleTests: 중력 배율, 낙하 제한, 법선 각도, 옆면 막기 규칙 5종
- PlayerContactPhysicsTests (Physics2D.Simulate): Box·StandardDoor 위 grounded, Piston_LDY는 프리팹이 생기면 실행(지금은 Ignore), 기존 Ground 마스크로는 문 위가 땅이 아님(증상 1 재현), Default·Ground·Object 레이어 위 grounded, 트리거 제외, 벽 옆면은 땅 아님, 옆면 테스트는 아래 7-4 참고

컴파일: Unity 6000.3.16f1 내장 Roslyn으로 Core / PlayerMotion / Assembly-CSharp / Assembly-CSharp-Editor / Tests, 그리고 플레이어 빌드(개발·릴리스) 조건까지 통과. 테스트 실행은 사용자 몫(배치 모드 금지).

## 6. 남은 문제 (수정 안 함)
- BoxStage2_LDY는 회전이 자유로움.
- `TitleSceneSetup.ApplyJumpTuning`은 셋업할 때마다 타이틀 jumpSpeed를 14로 되돌림(주석의 "정점 약 3.97"은 누르는 시간 상한 0.3초를 빼고 계산한 값이고, 실제로는 약 3.42).

## 7. 2차 작업 (같은 날)

### 7-1. 타이틀 값 동기화 (JJBMovementReader)
원래 깨져 있던 부분:
1. `jumpSpeed`·`maxJumpHoldTime`·`extraGravity`·`gravityDelay`를 FindProperty로 읽었는데, 지빈의 11-30 커밋 "점프 수정"(f3794ea) 이후 JJBPlayerJump에 없는 필드였음 → null → 메뉴가 NRE로 멈춤(TryRead가 false를 돌려주지도 못함). CodeAudit E-07에서 예고된 문제.
2. 읽는 대상이 최종 프리팹이 아니라 지빈의 옛 `Assets/JJB/Prefab/Player.prefab`이었음.
3. 스테이지 GroundCheck(발 기준 -0.13, 0.5×0.25)를 피벗·크기가 다른 AltPlayer에 그대로 복사했음 → 타이틀 땅 판정이 어긋남.
4. 값 이름은 같아도 모델이 달랐음. 타이틀은 "떼면 0, 0.15초 뒤 추가 중력", 스테이지는 지금 "높이·시간 → 중력"이라 값을 그대로 복사하면 같은 감각이 나오지 않음.

고친 내용:
- `JJBMovementReader`: `Assets/LDY/Resources/PlayerMoveSettings.asset`(없으면 코드 기본값)을 타입으로 읽어 최대 속도, 점프 속도(고정 스텝 보정 포함), 상승 중력, 정점 시간을 돌려줌.
- `TuningMapping.FromStage`: 상승 구간이 같도록 변환. 지연 0, 추가 중력 = (상승 중력 - AltPlayer 기본 중력) × 질량, 누르는 시간 = 정점 시간 + 한 스텝. `Apex()`로 타이틀 모델의 정점을 계산함.
- 땅 판정 값은 더 이상 복사하지 않음(타이틀 자체 값 유지).
- 메뉴 `LDY/Player/Sync Title Tuning From Stage/Dry Run`·`Apply`(옛 `Sync Title Tuning From JJB` 대체).
- 안전장치: 타이틀 발판은 현재 타이틀 정점(3.42) 기준으로 배치돼 있음. 변환 정점이 더 낮으면(기본값 2.8) **속도만 옮기고 점프 값은 유지**하며, 로그에 이유를 남김.
- 타이틀 모터에 없는 항목(가속·감속, 공중 배율, 하강 배율, 최고점 약화, 최대 낙하, 코요테, 버퍼, ×0.5 자르기)은 옮기지 않고 로그에 목록으로 남김.
- 테스트: `TuningMappingTests` 6개로 교체(상승 구간 일치·정점 2.8, 질량 비례, 최솟값, 현재 타이틀 정점 3.42, 누름 0, 속도만 옮기기).

### 7-2. 씬 오버라이드
YAML 읽기 결과, 플레이어 이동 값 오버라이드가 있는 씬:

| 씬 | 대상 | 값 | 처리 |
|---|---|---|---|
| `LDY/Scenes/Imported/Stage1-1_1-1` | PlayerMerged | moveSpeed 8, baseGravityScale 2, fallGravityMultiplier 3, coyoteTime 0.08, jumpBufferTime 0.08, maxFallSpeed 15 외 옛 필드 11개(jumpSpeed, maxJumpSpeed, minJumpSpeed, jumpHoldTime, jumpCutMultiplier, apexThreshold, apexGravityMultiplier, ground/airAcceleration·Deceleration) — 17개 모두 지금은 없는 필드 | 메뉴 Apply로 삭제 |
| `JJB/JJBLevel` (지빈 씬) | PlayerMerged | jumpForce, baseGravityScale (없는 필드) | 팀원 씬이라 보고만 |
| 나머지 16개 스테이지, Title, StageSelect, RopeTest, Spider/ArtTest | – | 없음 | – |

17개 모두 없는 필드라 1차 작업 이후에는 이미 무시되고 있음(1-1도 SO 값으로 동작). 메뉴는 YAML에 남은 찌꺼기를 지움.
메뉴 `LDY/Player/Movement/3. Revert Scene Overrides/Dry Run`·`Apply`: 모든 씬을 추가로 열어 플레이어 프리팹 인스턴스의 JJBPlayerMovement·JJBPlayerJump 오버라이드(단 `settings`, `m_Enabled`는 유지)를 나열함. Apply는 `Assets/LDY/`, `Assets/Scenes/LDY_` 씬에서만 지우고 저장함. 열려 있던 씬은 그대로 두고, 메뉴가 연 씬만 닫음.

### 7-3. 움직이는 발판 따라가기 (코드 분석, 플레이 확인 전)
PlayerBlockFollow는 프리팹·씬 어디에도 없음(GUID 검색). 따라서 발판 따라가기는 물리 접촉에만 의존함.

| 대상 | 이동 방식 | 위/아래 | 좌/우 |
|---|---|---|---|
| Stage1_MovingPlatformV (12개) | Kinematic, MovingBlockMotor `MovePosition`(DOTween Fixed) | 올라갈 때: 접촉으로 밀려 따라감. 내려갈 때: 중력(43.2)이 발판 속도(1.5칸/초)보다 커서 따라감(방향이 바뀌는 순간 1~2스텝 떨어질 수 있음) | – |
| Stage1_MovingPlatformH (10개) | 같은 방식, 가로 | – | **안 따라감** |
| HES Elevator (ElevatorStage2_LDY 2개) | **Rigidbody2D 없음**. `transform.DOMoveY`로 정적 콜라이더를 순간이동 | 올라갈 때: 겹침을 위치 보정으로 밀어내 따라가지만 떨림·파묻힘이 생길 수 있음. 내려갈 때: 중력으로 따라감 | – |
| LDY Piston 머리 | Kinematic `MovePosition`, 세로 | 올라갈 때 따라감. 내려찍을 때 중력보다 빠르면 떨어짐(의도된 동작일 수 있음). 프리팹 미생성 | – |

가로로 안 따라가는 원인: 플레이어 머티리얼 마찰이 0이고, 수평 속도를 매 스텝 월드 기준으로 정함(전: 즉시 대입, 후: HorizontalMotor). 그래서 발판이 발밑에서 빠져나감. 1차 작업 전에도 같았음.

수정안(적용 안 함):
1. GroundSensor가 디딤 콜라이더와 그 위치를 기억하고, 다음 스텝에 (위치 변화 ÷ dt)로 발판 속도를 구함. Kinematic `MovePosition`, DOTween transform 이동, 정적 콜라이더 순간이동 모두 처리됨. Kinematic의 `linearVelocity`가 MovePosition 속도를 돌려주는지 확실하지 않아 변위로 구하는 쪽이 안전함. 지금 GroundSensor의 `SupportVelocityY`도 같은 이유로 이 방식으로 바꾸는 게 맞음.
2. `JJBPlayerMovement.Drive`에서 HorizontalMotor를 발판 기준 상대 속도로 돌림: `vx = Step(rb.vx - 발판vx, …) + 발판vx`. 땅에 있을 때만 적용하고, 떠나는 순간의 속도는 공중 가속 규칙으로 서서히 바뀜.
3. 부모 붙이기(PlayerBlockFollow)는 쓰지 않음. Dynamic 바디를 움직이는 부모 아래 두면 보간·스케일(HTY 크기 조절 스킬이 바꾸는 발판 스케일)과 충돌함 → 제거 권장.
4. Elevator(HES 파일)는 Kinematic Rigidbody2D를 달고 `Rigidbody2D.DOMoveY`(물리 이동)로 바꾸면 올라갈 때 떨림이 사라짐 → HES에 요청할 목록.

### 7-4. 옆면 재현 테스트 수정
- 실패: `Cause_CapsuleClimbsLowCornerWithoutGuard`(기대 > 0.05, 실제 0.0346).
- 원인: 시간이 짧아서가 아니라 조건 때문. 테스트가 새 HorizontalMotor로 걸었는데, 이 방식은 "현재 속도 + 한 스텝 가속"만 넣는다. 첫 접촉 때만 5.5로 부딪혀 위로 1.63 튀고(법선 (-0.95, 0.31), 튐 높이 1.63²/(2×43.2) ≈ 0.031 ≈ 측정 0.0346), 그 뒤 밀어붙이는 속도는 1~1.5라 스텝당 위로 받는 속도 0.3~0.45가 중력 0.52~0.86을 못 넘는다. 버그가 보고된 예전 코드는 매 스텝 vx = 5를 대입하고 중력이 29.4라, 스텝당 위로 1.48 > 중력 0.59로 끝까지 올라탄다.
- 바꾼 조건: 두 조건(OldInstant: 예전 코드 vx 5 대입·중력 스케일 3·하강 ×2.5 / NewMotor: HorizontalMotor + GravityRule, 게임과 같은 순서)을 `WalkInto(높이, 조건, 가드)` 하나로 공유. 걷는 스텝 90 → 120, 바닥 20 → 40칸, 장애물에 실제로 닿았는지 확인.
- 테스트와 기준값:

| 테스트 | 조건 | 기준(계산값에 여유) | 예측 |
|---|---|---|---|
| Cause_OldInstantDrive_ClimbsLowCorner | 가드 없음, OldInstant, 0.3 | 상승 > 0.15 (모서리 높이의 절반). 전제: 스텝당 위로 1.48 > 중력 0.59 | 약 0.3 (끝까지 올라탐) |
| Cause_NewMotor_BumpsOnceButDoesNotClimb | 가드 없음, NewMotor, 0.3 | 0.4 × 첫 튐(0.031) < 상승 < 0.15 | 약 0.03~0.05 (지난번 0.0346) |
| Guard_WalkingIntoObjectSide_KeepsHeight ×4 | 가드 있음, 두 조건 × 높이 0.3·1.0 | 상승 < 0.02, 장애물 통과 안 함 | 약 0 |

### 7-5. 원인 가설 재현 실패 (측정값)
- `Cause_OldInstantDrive_ClimbsLowCorner` 실패. 측정 상승 **0.0038**, 최대 x **1.584**(장애물에 닿았지만 오르지 않음). 예측은 "스텝당 위로 1.483 > 중력 0.589 → 끝까지 오름"이었다.
- 최대 x 1.584 = 2 − 0.416이다. 캡슐 아래 반구의 0.3 높이 수평 반경(0.414)과 맞으므로 둥근 부분이 모서리에 닿은 것은 맞다. 그런데도 위쪽 속도가 생기지 않았다. "둥근 발바닥 법선이 위를 향해 몸이 들린다"는 계산 모델은 Unity 2D 물리의 실제 결과와 다르다. 법선이 실제로 어떻게 나오는지는 확인하지 못했다. 이제 테스트 결과에 첫 장애물 접촉의 법선·점 높이·속도를 남긴다(Explicit로 직접 실행하면 출력됨).
- 지난번 `Cause_CapsuleClimbsLowCornerWithoutGuard`(조건 변경 전, 가속 방식·고정 중력)의 측정 0.0346은 바뀐 조건에서 다시 재보지 않았다.
- 기준값은 낮추지 않았다. Cause 테스트 두 개는 `[Explicit]`로 바꿔 기본 실행에서 뺐다. 가드 테스트 4개는 그대로 둔다.
- 테스트 삭제, 측정 기록만 남김: `Cause_OldInstantDrive_ClimbsLowCorner`, `Cause_NewMotor_BumpsOnceButDoesNotClimb`를 지웠다(위 측정값이 기록). 가드 테스트 4개와 공용 함수(WalkInto 등)는 남겼다.
- 결론: 증상 2("옆면에 닿으면 살짝 뜸")의 원인은 아직 특정되지 않았다. 지금 가드(낮은 모서리 앞에서 멈춤)가 실제 원인을 막는지도 확인되지 않았다.

### 7-6. 다른 원인 후보 (코드·프리팹 근거, 수정 안 함)

| # | 후보 | 근거 | 재현해 볼 조건 | F2 접촉 패널에서 보일 모습 |
|---|---|---|---|---|
| 1 | 단방향 발판 이펙터의 밀어 올리기 | Stage1_MovingPlatformV/H(22개) PlatformEffector2D 단방향, surfaceArc 160. 1-1 Platform 타일맵 단방향, arc 180. 옆에서 들어오면 접촉이 꺼져 겹치고, 겹침이 위쪽으로 가장 얕아지는 순간 접촉이 켜져 위로 밀어냄 | 세로 발판이 발 높이를 지나갈 때 옆에 서 있기, 가로 발판 윗면이 발보다 조금 높을 때 옆으로 걸어 들어가기 | 발판 이름 [Ground] Kinematic, 법선 y ≈ 1, 깊이 음수(겹침) |
| 2 | 겹친 상태에서 콜라이더가 고체로 바뀜 | OpacityObj_HTY가 매 프레임 알파 < 0.9이면 트리거, 아니면 고체(OpacityBlock 38개). DarkOnlyBlock(LDY, 40개)이 콜라이더를 켜고 끔. CuttingBlock 27개 | 투명/어둠 상태에서 블록 안에 들어간 뒤 상태 해제 | 블록 이름, 깊이 큰 음수, Δy 한 번에 큼 |
| 3 | 오브젝트 크기 변경 | ReScaleObject_HTY가 Box·BoxStage2의 localScale을 ×0.5/×1.5로 즉시 바꿈 | 플레이어 옆·아래 상자를 크게 만들기 | Box [Ground/Default] Dynamic, 깊이 음수 |
| 4 | 움직이는(순간이동하는) 콜라이더 | Elevator(HES)는 Rigidbody2D 없이 transform.DOMoveY(정적 콜라이더 순간이동). MovingBlockMotor의 blockLayer는 Ground만이라 플레이어 앞에서 멈추지 않음. 피스톤 머리는 Kinematic | 엘리베이터 옆에 붙어 서 있기, 가로 발판이 다가올 때 | platform [Default] Static인데 Δy 발생 / 발판 Kinematic |
| 5 | 동적 상자·드래그 반작용 | DragSkill_HTY가 플레이어 FixedJoint2D를 상자에 연결하고 상자 질량을 10으로 바꿈. Box는 중력 0·질량 1000·감쇠 0이라 한 번 밀리면 계속 떠다님. BoxStage2_LDY는 회전 자유. MovingBlock이 PushableBlock을 밀어 플레이어 쪽으로 보낼 수 있음 | C키로 상자를 끌며 다른 물체에 비비기, 떠다니는 상자 옆에 서기 | Box Dynamic, 점프 아닌데 vy 양수 |
| 6 | 플레이어 위치를 직접 옮김 | TpPlayer_HTY가 `transform.parent.position = pointer`(겹침 검사 없음), AltModeController 복귀(Rigidbody2DPlayerBody.position), PlayerDeath의 x 보정 | 텔레포트·Alt 복귀 지점이 벽·바닥에 걸칠 때 | 이동 직후 Δy 큼, 깊이 음수 |
| 7 | 보이는 것만 뜸 | 보간 Extrapolate: 표시 위치 = 몸 + 속도×경과 시간이라 순간 vy가 그대로 보임. 착지·애니 상태 전환에 따른 스프라이트 위치 | 벽에 비비며 걷기 | 몸 y 변화는 거의 0인데 "표시 y − 몸 y" 차이가 튐 |
| 8 | 오브젝트 콜라이더 모양 | BoxStage2_LDY·BoxStage3_LDY Variant가 콜라이더를 1×1·오프셋 0으로 강제(그림 크기와 무관). 원본 BoxStage2는 0.35×0.4·오프셋 0.2였음 | 그림보다 큰 콜라이더 모서리에 닿기 | 접촉점이 그림 밖 |

플레이어 콜라이더 크기를 바꾸는 코드는 없다(ReScaleObject_HTY는 Box·BoxStage2에만 붙어 있음).

### 7-7. F2 접촉 디버그
- 상단 "접촉" 버튼 → 패널: 물리 스텝 간 y 변화, 몸 y·표시 y·차이, 지금 접촉 중인 콜라이더(이름, 레이어, 콜라이더 종류, Static/Kinematic/Dynamic, 법선, 발 기준 접촉 높이, 겹침 깊이; 트리거 제외).
- "뜸 기록": 땅에 있다가 점프 없이 한 스텝에 0.003칸 넘게 올라간 순간을 최근 8개까지 그 순간의 접촉 목록과 함께 남긴다. F2 창을 닫아 둬도 기록됨.
- "뜨면 일시정지" 체크 시 그 스텝에서 에디터를 멈춘다(Debug.Break, 에디터에서만 동작).
