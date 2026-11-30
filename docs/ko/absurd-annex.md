# 황당 별관 — 픽셀 텍스처, 황당 퍼즐, HCI 텔레메트리

🌐 [English](../en/absurd-annex.md) · **한국어**

**황당 별관**은 Lab 04를 마치면 열리는 보너스 공간입니다. 일부러 엉뚱하게 만든 세 가지 메커니즘과, 분석할 수 있는 작은 실험을 함께 담았습니다.

- **강제 원근법**(*Superliminal* 스타일): 잡은 물체가 시각(visual angle)을 그대로 유지하므로, 먼 벽을 보면 거대해지고 질량도 부피에 따라 m₀·r³로 커집니다.
- **던지고 감기**(*How to Fish* 스타일): 멀리 있는 물체를 낚습니다. 줄을 1m 감을 때마다 물체가 가까워지면서 같은 시각을 유지하도록 줄어듭니다.
- **불가능한 방**: 방을 둘러싼 U자 복도를 걷는 동안, 등 뒤에서 방이 바뀝니다.

모든 것은 프리미티브와 절차적 오디오로 만들었습니다. 외부 모델, 커스텀 셰이더, 렌더 파이프라인 수정은 쓰지 않았습니다. 같은 코드가 데스크톱(마우스)과 Meta Quest(컨트롤러)에서 동작합니다.

## ▶️ 설정(에디터에서 한 번)

1. **`Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity`**를 엽니다.
2. **DEPTHLAB ▸ Absurd Annex ▸ Build Or Rebuild**를 실행합니다. 이 메뉴는 세 가지를 합니다.
   - x = 60 위치에 **`Absurd Annex`**를 만듭니다(입장 전까지 비활성).
   - 로비 메뉴 왼쪽에 **`Absurd Annex Portal`**을 만듭니다.
   - 픽셀 텍스처 패스를 실행합니다.

   다시 실행하면 이 두 오브젝트만 교체하며, 기존 하이어라키 이름은 바꾸지 않습니다.
3. *(선택)* **DEPTHLAB ▸ Pixel Textures ▸ Import Minecraft Pack Into LocalOnly…**로 리소스 팩의 `textures/blocks` 폴더를 고른 뒤 **Generate And Apply**를 다시 실행합니다. 복사본은 git이 무시하는 `Assets/DepthLab/LocalOnly/`에만 저장되므로 제3자 텍스처가 커밋되지 않습니다. 팩은 로컬 미리보기용으로만 쓰세요. 커밋하기 전에는 `Assets/DepthLab/LocalOnly/`를 지우고 **Generate And Apply**를 다시 실행해, 커밋되는 머티리얼이 절차적 텍스처를 가리키게 합니다.
4. **DEPTHLAB ▸ Localization ▸ Apply Chinese In Place**를 실행합니다. 새 중국어 글리프를 정적 아틀라스에 미리 구워 두어, Quest가 게임 도중에 글리프를 래스터화하지 않게 합니다.
5. 씬을 저장합니다.

| 메뉴 | 용도 |
|---|---|
| DEPTHLAB ▸ Absurd Annex ▸ Build Or Rebuild | 별관, 노바 안내원, 로비 포털을 생성하거나 다시 생성 |
| DEPTHLAB ▸ Absurd Annex ▸ Remove | 별관과 포털 삭제(실행 취소 가능) |
| DEPTHLAB ▸ Absurd Annex ▸ Open Telemetry Folder | 이 PC의 CSV 폴더 열기 |
| DEPTHLAB ▸ Pixel Textures ▸ Generate And Apply (Open Scenes) | 16×16 텍스처, 픽셀 머티리얼, 박스 UV 메시를 만들어 적용 |
| DEPTHLAB ▸ Pixel Textures ▸ Revert To Flat (Open Scenes) | 원래 머티리얼로 되돌리기 |

## 🎮 조작

| 동작 | 데스크톱 | Meta Quest |
|---|---|---|
| 물체 잡고 크기 바꾸기(4.5m 이내) | 물체에 **왼쪽 버튼**을 누른 채 다른 곳을 보고 놓기 | 컨트롤러 레이로 **트리거**를 누른 채 다른 곳을 겨누고 놓기 |
| 낚싯대 집기/돌려놓기 | 홀 입구 오른쪽 거치대 **클릭** | 거치대에 **트리거** |
| 던지기 | **왼쪽 버튼**을 눌러 힘 모으기(최대 1.2초), 커서 목표에서 놓기 | 레이로 겨누고 **트리거**를 누른 채 휘두르고 놓기(빠를수록 멀리) |
| 감기 | **휠** 또는 **스페이스** 누르기 | **손목 돌리기**(방향 무관) 또는 **A/X** 누르기 |
| 놓기/낚싯대 넣기 | **F** | **B/Y** |
| 응답(오리, 가리키기, 예/아니요) | **왼쪽 클릭** | **트리거** |
| 이동·시점·일시정지·복구 | 실험실과 동일(WASD, 오른쪽 버튼, Esc, R) | 실험실과 동일(스틱, 메뉴 버튼) |

## 🧩 진행

| 단계 | 할 일 | 측정 내용 |
|---|---|---|
| 압력판 | 10kg 상자를 키워 압력판을 60kg으로 만들기 | 강제 원근 배치(거리, 배율, 질량) |
| 낚시 | 낚싯대로 높은 단 위 열쇠를 낚기(장화는 미끼) | 비등형 원격 조작(던지기 속도, 감기 속도, 걸림→획득 시간) |
| 슬롯 | 열쇠를 60cm ± 20%로 맞춰 슬롯에 넣기 | 강제 원근을 이용한 크기 보정(시도 횟수, 배율) |
| 오리 | 문 앞에서 실제로 가장 큰 오리 클릭 | 크기 항등성: 다섯 오리의 시각이 모두 같음 |
| 걷기 | U자 복도를 걷는 동안 등 뒤에서 방이 바뀜 | 변화맹 / 불가능한 공간(교체 시 look-dot) |
| 가리키기 | 처음 들어온 위치를 가리키기 | 공간 갱신(부호 있는 방위 오차, 반응 시간) |
| 질문 | 이 방이 오리 방과 같은 곳인가? | 중첩 인식(예/아니요, 반응 시간) |

모든 안내는 노바가 제시합니다. 텍스트는 현지화되어 있으며 **L** 키로 언어를 바꿀 수 있습니다.

## 🧪 실험 조건

세션 사이에 **로비 포털 콘솔**에서 조건을 설정합니다. 참가자 번호 ±, **픽셀 텍스처 켬/끔**, **안내 어조 황당/중립**, **파일럿 잠금 해제**가 있습니다. 파일럿 잠금 해제를 켜면 Lab 04 전에도 입장할 수 있습니다. 모든 값은 PlayerPrefs에 저장됩니다.

데스크톱 빌드는 실행 옵션도 받습니다. 실행 옵션은 실행할 때마다 한 번 저장값을 덮어씁니다.

```
DepthLab.exe -participant 7 -texture off -tone neutral -absurd-unlock
```

두 어조는 같은 지시 내용을 담고 표현만 다릅니다. 어느 어조도 방 교체를 언급하지 않습니다.

## 🧱 픽셀 텍스처

- 텍스처는 절차적으로 만든 그레이스케일 16×16 패턴입니다(돌, 판자, 벽돌, 타일, 금속, 물, 금, 양모). 따라서 각 머티리얼의 기본 색이 텍스처를 물들입니다.
- 임포트 설정은 **Point(no filter)**, **압축 없음**, Repeat 랩입니다. **밉맵은 일부러 켜 둡니다.** 밉맵이 없으면 Point 필터 텍셀이 움직이는 헤드셋에서 심하게 반짝입니다.
- 픽셀 버전은 불투명 URP Lit/Simple Lit 머티리얼로만 만들고, 스무스니스를 낮게 설정합니다. 다음은 건드리지 않습니다.
  - 이름에 `NoPixel`이 있는 머티리얼
  - 이름에 `Sample`, `Reflector`, `Mirror`가 있는 머티리얼(Lab 04는 이들의 스무스니스를 과제 단서로 씁니다)
  - 알파 클립 머티리얼, 노바의 머티리얼, 언릿·투명 이펙트
- 큐브에는 **1m당 1타일**인 공유 박스 UV 메시를 써서, 바닥이 깔끔한 **결 기울기(texture gradient)** 깊이 단서를 만듭니다.
- 픽셀 조건과 평면 조건은 **평균 휘도를 맞춥니다**. 각 픽셀 버전의 색조를 해당 패턴의 평균 회색값으로 나누므로, 두 조건은 밝기가 아니라 텍스처만 다릅니다.
- 아주 어두운 실험실 머티리얼(휘도 < 0.18)은 패턴이 보이도록 먼저 0.18로 끌어올립니다. 별관 머티리얼은 모두 이보다 밝으므로 실험에 쓰이는 표면에는 영향이 없습니다.
- 오리 자극은 `NoPixel`입니다. 그렇지 않으면 오리 자체의 텍셀 밀도가 실제 크기를 드러내어 크기 항등성 과제가 오염됩니다.
- `PixelTextureSwitch`가 시작할 때와 콘솔에서 평면/픽셀 머티리얼을 교체하므로, **픽셀/평면 조건**은 토글 하나로 바뀝니다.

## 📈 텔레메트리

입장할 때마다 UTF-8 CSV 파일 하나(LF 줄바꿈, 버퍼링 후 2초마다 플러시)를 다음 위치에 씁니다.

- `Application.persistentDataPath/DepthLabTelemetry/<참가자>_<yyyyMMdd-HHmmss>.csv`
- **Windows:** `%USERPROFILE%\AppData\LocalLow\<회사>\<제품>\DepthLabTelemetry\` — 에디터의 **Open Telemetry Folder**로 열 수 있습니다.
- **Quest:** `/sdcard/Android/data/<패키지>/files/DepthLabTelemetry/` — `adb pull`로 가져옵니다.

파일에는 두 종류의 행이 있습니다. **pose** 행은 100ms마다, **이벤트** 행은 이벤트마다 기록됩니다.

| 열 | 의미 |
|---|---|
| `session_id`, `participant_id` | 파일 이름 줄기, 참가자(예: `P07`) |
| `modality` | XR 장치가 활성이면 `vr_6dof`, 아니면 `desktop_2d` |
| `texture_cue`, `tutor_tone` | 세션 시작 시의 `pixel`/`flat`, `absurd`/`neutral` |
| `t_s`, `frame` | 세션 시작 후 초, Unity 프레임 번호 |
| `room` | `lobby`, `hall`, `p1`, `p2`, `p3`, `room_a`, `room_b`, `outside` |
| `event`, `target` | `pose` 또는 이벤트 이름(아래), 대상 물체·오리·문·노바 큐 id |
| `distance_m` | 눈→물체 거리(grab, release, hook), 문 앞 시점까지의 수평 거리(duck), 출발점까지(point), 조준 거리(데스크톱 cast) |
| `scale_ratio`, `mass_kg` | 원래 크기 대비 배율과 질량 m₀·r³. 열쇠 크기 = 2.4m × 배율. 오리는 가장 가까운 오리 대비 실제 크기 |
| `visual_angle_deg` | 눈에서 본 시각(grab, release, duck) |
| `speed_mps` | 던지기 속도(cast, hook, land), 평균 감기 속도(catch), 충돌 속도(impact) |
| `line_m` | 줄 길이(hook, land), 감은 미터(catch) |
| `input_mode` | `mouse`, `left_controller`, `right_controller` |
| `look_dot`, `in_view` | 교체 시 머리 정면과 방 중심의 평면 코사인, 바뀐 형상이 보였는지 여부(항상 0) |
| `response` | 이벤트 결과(아래 참조) |
| `error_deg` | 부호 있는 가리키기 오차. 양수 = 실제 방향보다 오른쪽 |
| `rt_ms` | 노바 안내부터의 시간(duck, point), 질문 표시부터(probe), 걸림→획득(catch) |
| `head_x`…`head_pitch` | 별관 좌표의 머리 자세: 미터와 도 |
| `head_speed_dps` | 직전 pose 구간의 머리 각속도 |
| `frame_ms`, `frame_ms_max` | 프레임 시간. pose 행은 구간 평균과 최대(72fps ≈ 13.9ms) |

| 이벤트 | 비고 |
|---|---|
| `session_start` / `session_end` | 플랫폼과 버전 / 도달 단계, `completed`·`left`·`quit` |
| `pause` / `resume` / `restart` | 일시정지 구간은 반응 시간에서 제외 |
| `enter` | `hall`·`room_a`·`room_b` 첫 진입 |
| `nova`, `hint`, `repeat` | 제시된 대사(큐 id), 힌트 요청, '다시 말하기' |
| `grab` / `release` | 강제 원근, `released` 또는 `cancelled` |
| `impact` | 놓은 뒤 첫 충돌(속도, 질량) |
| `equip` / `stow` / `cast` / `land` / `retract` | 낚싯대 사용. `cast` 응답: `aimed`(레이 목표까지 닿을 수 있음) 또는 `out_of_reach` |
| `hook` / `catch` / `drop` | 던지고 감기 결과. `drop` 응답: `decoy`, `unhooked`, `dropped`, `stow` |
| `plate` | `insufficient`(최대 20초에 한 번) 또는 `latched` |
| `socket` | `ok`, `too_small`, `too_big`, `wrong_object` |
| `duck` | 시도마다 `correct` 또는 `wrong` |
| `swap` | 방이 바뀐 순간(당시 look-dot) |
| `point` | 부호 있는 오차와 반응 시간 |
| `probe` | `yes`(같은 위치임을 알아챔) 또는 `no` |
| `respawn`, `door_open` | 관리용 |

## ⚙️ 성능과 편안함

- 입력은 `LateUpdate`에서 프레임당 한 번 읽습니다.
- 물리 질의는 미리 할당한 버퍼와 씬의 `PhysicsScene`을 씁니다.
- 오디오는 절차적 클립 8개를 풀링된 보이스 4개로 재생합니다.
- CSV 기록기는 `StringBuilder` 하나와 64KB 버퍼를 재사용합니다.
- 입장과 재시작 외에는 게임이 카메라를 움직이지 않습니다. 노바는 옆에서 느긋하게 따라오고, 방 교체는 시야 밖에서만 일어납니다.
