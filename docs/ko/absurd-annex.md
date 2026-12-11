# 황당 별관 — 픽셀 텍스처, 황당 퍼즐, HCI 텔레메트리

🌐 [English](../en/absurd-annex.md) · **한국어**

**황당 별관**은 Lab 04를 마치면 열리는 보너스 공간입니다. 일부러 엉뚱하게 만든 세 가지 메커니즘과, 분석할 수 있는 작은 실험을 함께 담았습니다.

- **강제 원근법**(*Superliminal* 스타일): 잡은 물체가 시각(visual angle)을 그대로 유지하므로, 먼 벽을 보면 거대해지고 질량도 부피에 따라 m₀·r³로 커집니다.
- **던지고 감기**(*How to Fish* 스타일): 멀리 있는 물체를 낚습니다. 줄을 1m 감을 때마다 물체가 가까워지면서 같은 시각을 유지하도록 줄어듭니다.
- **불가능한 방**: 방을 둘러싼 U자 복도를 걷는 동안, 등 뒤에서 방이 바뀝니다.

별관은 프리미티브, 절차적 오디오, 프로젝트의 `Texture/minecraft` 팩에 있는 마인크래프트 블록 텍스처, 프로젝트의 `Models` 폴더에 있는 모델로 만들었습니다([참조 모델](#-참조-모델) 참고). 커스텀 셰이더와 렌더 파이프라인 수정은 쓰지 않았습니다. 같은 코드가 데스크톱(마우스)과 Meta Quest(컨트롤러)에서 동작합니다.

## ▶️ 설정(에디터에서 한 번)

1. **`Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity`**를 엽니다.
2. **DEPTHLAB ▸ Absurd Annex ▸ Build Or Rebuild**를 실행합니다. 이 메뉴는 네 가지를 합니다.
   - 참조 모델을 메시, 머티리얼, 프리팹으로 만듭니다(`Assets/DepthLab/Generated/ReferenceModels`).
   - x = 60 위치에 **`Absurd Annex`**를 만들고 모델을 배치합니다(입장 전까지 비활성).
   - 로비 메뉴 왼쪽에 **`Absurd Annex Portal`**을 만듭니다.
   - 픽셀 텍스처 패스를 실행합니다. `Assets` 옆에 `Texture/minecraft`가 있으면, 먼저 그 폴더에서 `Assets/DepthLab/Minecraft`의 복사본을 갱신합니다.

   다시 실행하면 이 두 오브젝트만 교체하며, 기존 하이어라키 이름은 바꾸지 않습니다.
3. *(선택)* 다른 리소스 팩을 써 보려면 **DEPTHLAB ▸ Pixel Textures ▸ Import Minecraft Pack Into LocalOnly…**로 그 팩의 `textures/blocks` 폴더를 고른 뒤 **Generate And Apply**를 다시 실행합니다. 메뉴 이름은 예전 그대로지만, 복사본은 이제 `Assets/DepthLab/Minecraft`에 저장됩니다. `Texture/minecraft` 폴더가 있으면 Build Or Rebuild가 그 팩을 다시 가져오므로 복사본이 다시 바뀝니다.
4. **DEPTHLAB ▸ Localization ▸ Apply Chinese In Place**를 실행합니다. 새 중국어 글리프를 정적 아틀라스에 미리 구워 두어, Quest가 게임 도중에 글리프를 래스터화하지 않게 합니다.
5. 씬을 저장합니다.

| 메뉴 | 용도 |
|---|---|
| DEPTHLAB ▸ Absurd Annex ▸ Build Or Rebuild | 별관, 노바 안내원, 로비 포털을 생성하거나 다시 생성 |
| DEPTHLAB ▸ Absurd Annex ▸ Remove | 별관과 포털 삭제(실행 취소 가능) |
| DEPTHLAB ▸ Absurd Annex ▸ Open Telemetry Folder | 이 PC의 CSV 폴더 열기 |
| DEPTHLAB ▸ Pixel Textures ▸ Generate And Apply (Open Scenes) | 마인크래프트 블록으로 픽셀 머티리얼과 박스 UV 메시를 만들어 적용 |
| DEPTHLAB ▸ Pixel Textures ▸ Revert To Flat (Open Scenes) | 원래 머티리얼로 되돌리기 |
| DEPTHLAB ▸ Reference Models ▸ Build Prefabs | 변환된 모든 모델을 메시, 머티리얼, 프리팹으로 만들기 |
| DEPTHLAB ▸ Diagnostics ▸ Report Z-Fighting (Open Scenes) | 두 오브젝트의 면이 같은 평면에서 겹치는 곳(깜빡임)을 보이는 것과 숨은 것으로 나눠 나열하고 `Logs/ZFightingReport.tsv`에 저장 |
| DEPTHLAB ▸ Diagnostics ▸ Fix Known Z-Fighting (Open Scenes) | 알려진 사례(실험실 출구 상인방, 교체 방 벽, 난간, AK-12, 프로토타입 늑골)의 수정을 다시 적용. 두 번 실행해도 안전 |

지오메트리를 옮기거나 크기를 바꾼 뒤에는 **Report Z-Fighting**을 실행하세요. 콘솔에 **0 visible z-fighting pairs**가 나와야 합니다. 숨은 쌍(바닥에 닿은 벽 밑면, 눈높이보다 높은 벽 윗면, 방 바깥쪽 면)은 보이지 않으므로 그대로 둡니다.

## 🎮 조작

| 동작 | 데스크톱 | Meta Quest |
|---|---|---|
| 물체 잡고 크기 바꾸기(4.5m 이내) | 물체에 **왼쪽 버튼**을 누른 채 다른 곳을 보고 놓기 | 컨트롤러 레이로 **트리거**를 누른 채 다른 곳을 겨누고 놓기 |
| 낚싯대 집기/돌려놓기 | 홀 입구 오른쪽 거치대 **클릭**(마지막 관문에서는 테스트실 거치대. 낚싯대가 그리로 옮겨짐) | 거치대에 **트리거** |
| 던지기 | **왼쪽 버튼**을 눌러 힘 모으기(최대 1.2초), 커서 목표에서 놓기 | 레이로 겨누고 **트리거**를 누른 채 휘두르고 놓기(빠를수록 멀리) |
| 감기 | **휠** 또는 **스페이스** 누르기 | **손목 돌리기**(방향 무관) 또는 **A/X** 누르기 |
| 잡은 것 놓기, 한 번 더 누르면 낚싯대 내려놓기(떨어진 낚싯대는 클릭해서 다시 집기) | **F** | **B/Y** |
| 돌격소총(낚싯대 거치대 오른쪽) 집기, 발사, 내려놓기 | **클릭**해서 집기, **왼쪽 클릭** 발사, **F** 내려놓기 | **트리거**로 집기, **트리거** 발사, **B/Y** 내려놓기 |
| 떠다니는 총 얻기(AK-47, NT-1 개틀링, NT-1 빔 라이플) | 던져서 감아 오기(바로 장착됨) | 같음 |
| 응답(오리, 가리키기, 예/아니요) | **왼쪽 클릭** | **트리거** |
| 이동·시점·일시정지·복구 | 실험실과 동일(WASD, 오른쪽 버튼, Esc, R) | 실험실과 동일(스틱, 메뉴 버튼) |

## 🧩 진행

| 단계 | 할 일 | 측정 내용 |
|---|---|---|
| 압력판 | 10kg 상자를 키워 압력판을 60kg으로 만들기 | 강제 원근 배치(거리, 배율, 질량) |
| 낚시 | 낚싯대로 높은 단 위 열쇠를 낚기(장화는 미끼) | 비등형 원격 조작(던지기 속도, 감기 속도, 걸림→획득 시간) |
| 슬롯 | 열쇠를 60cm ± 20%로 맞춰 슬롯에 넣기 | 강제 원근을 이용한 크기 보정(시도 횟수, 배율) |
| 오리 | 문 앞에서 실제로 가장 큰 오리 클릭. 정답 뒤에는 오리들이 난간 뒤로 걸어와 작은 것부터 큰 것 순으로 한 줄로 서서 속임수가 보임. 그 뒤로는 클릭하면 꽥 하고 폴짝 | 크기 항등성: 다섯 오리의 시각이 모두 같아서 거리 단서(바닥 무늬, 원근, 양안 시차, 운동 시차)로만 실제 크기를 알 수 있음. 공개는 답한 뒤에 하므로 측정에 영향 없음 |
| 걷기 | U자 복도를 걷는 동안 등 뒤에서 방이 바뀜 | 변화맹 / 불가능한 공간(교체 시 look-dot) |
| 가리키기 | 처음 들어온 위치를 가리키기 | 공간 갱신(부호 있는 방위 오차, 반응 시간) |
| 최종 관문 | 테스트실 바닥 웅덩이의 신관 탱크를 손까지 감아 오거나(손에 닿으면 폭발) 쏘거나, 출구에 박힌 탱크를 세 번 쏘면, 출구를 막은 탱크와 벽 마개가 날아갑니다. 구멍으로 나가면 처음 복도입니다 | 바뀐 방이 출발점과 어떻게 이어지는지(폭발·탈출 이벤트) |

모든 안내는 지금 있는 구역의 **벽 단말기**에 표시됩니다(램프 깜빡임, 짧은 비프음). 따라다니는 것은 없습니다. 문이 열리면 문 위 램프가 초록으로 켜집니다. 텍스트는 현지화되어 있으며 **L** 키로 언어를 바꿀 수 있습니다. [최종 라운드](final-round.md)도 참고하세요.

## 🧪 실험 조건

세션 사이에 **로비 포털 콘솔**에서 조건을 설정합니다. 참가자 번호 ±, **픽셀 텍스처 켬/끔**, **안내 어조 황당/중립**, **파일럿 잠금 해제**가 있습니다. 파일럿 잠금 해제를 켜면 Lab 04 전에도 입장할 수 있습니다. 모든 값은 PlayerPrefs에 저장됩니다.

데스크톱 빌드는 실행 옵션도 받습니다. 실행 옵션은 실행할 때마다 한 번 저장값을 덮어씁니다.

```
DepthLab.exe -participant 7 -texture off -tone neutral -absurd-unlock
```

두 어조는 같은 지시 내용을 담고 표현만 다릅니다. 어느 어조도 방 교체를 언급하지 않습니다.

## 🧱 픽셀 텍스처

- 기본 텍스처는 프로젝트의 `Texture/minecraft` 팩에서 `Assets/DepthLab/Minecraft`로 복사한 마인크래프트 블록입니다. 돌, 참나무 판자, 벽돌, 석재 벽돌(바닥), 철 블록(금속), 고인 물, 금 블록, 흰색 양털을 씁니다. 각 블록은 애니메이션의 첫 프레임을 최대 32px로 포인트 샘플링한 것입니다. 없는 블록은 절차적 그레이스케일 16×16 패턴으로 대신합니다.
- 임포트 설정은 **Point(no filter)**, **압축 없음**, Repeat 랩입니다. **밉맵은 일부러 켜 둡니다.** 밉맵이 없으면 Point 필터 텍셀이 움직이는 헤드셋에서 심하게 반짝입니다.
- 픽셀 버전은 불투명 URP Lit/Simple Lit 머티리얼로만 만들고, 스무스니스를 낮게 설정합니다. 다음은 건드리지 않습니다.
  - 이름에 `NoPixel`이 있는 머티리얼(참조 모델 자체의 머티리얼 포함)
  - 이름에 `Sample`, `Reflector`, `Mirror`가 있는 머티리얼(Lab 04는 이들의 스무스니스를 과제 단서로 씁니다)
  - 알파 클립 머티리얼, 노바의 머티리얼, 언릿·투명 이펙트
- 큐브에는 **1m당 1타일**인 공유 박스 UV 메시를 써서, 바닥이 깔끔한 **결 기울기(texture gradient)** 깊이 단서를 만듭니다.
- ⚠️ **마인크래프트 블록은 밝기를 맞추지 않습니다.** 블록은 자기 색을 그대로 유지하고, 평면 머티리얼의 색은 35% 강도로만 색조를 더합니다. 대부분의 블록은 어둡습니다(평균 휘도 약 0.2–0.4, 양털은 약 0.72). 따라서 픽셀 조건의 표면은 텍스처가 있을 뿐 아니라 더 어둡습니다. 밝기를 텍스처 요인의 혼입 변수로 다루거나 한계로 보고하세요. 별관은 두 조건 모두에서 평면 환경광을 (0.42, 0.44, 0.48)로 올려, 어두운 블록도 잘 보이게 합니다.
- **평균 휘도를 맞추는 것은 절차적 대체 패턴뿐입니다.** 색조를 패턴의 평균 회색값으로 나누고, 아주 어두운 머티리얼(휘도 < 0.18)은 먼저 0.18로 끌어올립니다.
- 오리 자극은 `NoPixel`입니다. 그렇지 않으면 오리 자체의 텍셀 밀도가 실제 크기를 드러내어 크기 항등성 과제가 오염됩니다.
- `PixelTextureSwitch`가 시작할 때와 콘솔에서 평면/픽셀 머티리얼을 교체하므로, **픽셀/평면 조건**은 토글 하나로 바뀝니다.

## 🤖 참조 모델

별관은 프로젝트의 `Models` 폴더에 있는 모델(Paradox `.mesh` 파일과 `.dds` 텍스처)을 씁니다. `Tools/pdx_to_unity.py`(Python 3, numpy, Pillow 필요)가 이를 한 번 `Assets/DepthLab/ReferenceModels`로 변환합니다.

- `Meshes/*.bytes`: 위치, 법선, UV, 인덱스. 이미 Unity 좌표계이며 +Z를 바라봅니다.
- `Textures/*.png`: RGB, 최대 1024px.

Build Or Rebuild(또는 **Reference Models ▸ Build Prefabs**)가 이를 `Assets/DepthLab/Generated/ReferenceModels`의 메시, URP Lit 머티리얼, 프리팹으로 만듭니다. 별관에 배치하지 않은 모델(Scorpion, Challenger 2 사막형, RGC-80 색상 변형)은 프리팹을 씬에 끌어다 놓아 쓰면 됩니다. 애니메이션(`.anim`)은 변환하지 않습니다. 기본 자세의 예외는 민병대 경비원입니다. `pdx_to_unity.py`가 그의 뼈대와 스킨 가중치(`Skins/*.bytes`)도 쓰고, `AbsurdGuard`가 코드로 뼈를 움직입니다(팔 내리기, 걷기, 움찔, 쓰러짐).

| 위치 | 모델 | 크기 | 역할 |
|---|---|---|---|
| 로비, 홀 문 옆 | AGL 민병대 보병(스킨) | 1.8m | 경비원이자 유일한 친숙한 크기 단서(사람). 별관 어디든 플레이어를 따라옴(3차). 연못은 돌아서 가며 들어가지 않음. 소총에 맞으면 빨갛게 번쩍이고, 마지막 한 대에 `Hurt01`, 다섯 번 맞으면 12초 동안 쓰러짐(`Hitdown`) |
| 낚싯대 거치대 | AK-12 | 0.94m | 장식. 콜라이더가 없어 클릭이 거치대에 그대로 닿습니다 |
| 낚싯대 | EFS 빔 사벨 손잡이 | 0.3m | 낚싯대 손잡이 |
| 홀 입구 서쪽 | RX-78-2 | 받침대 위 0.6m 피규어 | **잡을 수 있음**(`gundam_figure`, 1.5kg). 강제 원근으로 약 4.8m까지 키울 수 있습니다 |
| 홀 서쪽 | Challenger 2 | 길이 7.6m | 앞으로 처박혀 포구가 바닥에 닿음. 포신을 따라 난 경사(약 34°)로 포탑 위에 올라가 열쇠를 노릴 수 있음 |
| 홀 서쪽 | RX-78-2 | 4.6m 동상 | "신격화": 빛나는 받침대 위에 떠서 스스로 돌며 후광과 떠오르는 문양이 있음. 소총으로 여덟 번 맞히면 산산조각 나고 15초 뒤 다시 생김. 피규어와 같은 메시 |
| 홀 동쪽 | RX-78 NT-1(위와 같은 동상), 방패와 개틀링(떠다님) | 4.6m | 떠다니는 부품은 낚싯대에 걸리거나 소총에 맞아 떨어질 때까지 떠다님 |
| 홀 동쪽 | RGC-80(짐 캐논) 동상, NT-1 빔 라이플(떠다님) | 4.6m, 2.6m | 위와 같음 |
| 홀 입구 위 높이 | AK-47(떠다님) | 1.1m | 낚아 내리면 손에 든 실제 소총이 됨(`AK` 소리). 닿지 않는 곳에 떨어지면 다시 떠오름. 4차: 떠다니는 NT-1 개틀링(`laser`)과 빔 라이플(`laserAssultRifle`)도 같은 방식이며, 손에서는 들 수 있는 크기로 줄어듦 |
| 홀 입구 동쪽 | T24(4차) | 1.1m | AK-12 옆 두 번째 거치대. 쏠 수 있는 총(`machinegun`). AK-12는 `Machinegun02` |

- AK-12와 손잡이를 뺀 모든 장식 모델에는 박스 콜라이더가 있습니다. 모든 모델은 거치대, 슬롯, 문, 연못, 열쇠 단, 열쇠까지의 중앙 시선을 피해 배치했습니다.
- **텍스처 조건:** 모델 머티리얼(`<texture> NoPixel`)마다 텍스처의 면적 가중 평균색으로 만든 텍스처 없는 쌍둥이(`<texture> Flat NoPixel`)가 있습니다. 둘 다 `PixelTextureSwitch`에 등록되므로, **평면** 조건에서는 모델의 텍스처도 사라집니다.
- 에디터에서 **Revert To Flat**은 모델도 평면 쌍둥이로 바꾸지만, **Generate And Apply**는 다시 되돌리지 않습니다. **Build Or Rebuild**로 복원하세요. 실행 중에는 텍스처 스위치가 항상 현재 조건을 적용하므로 참가자에게는 영향이 없습니다.
- **텔레메트리:** 피규어를 잡으면 대상 `gundam_figure`로 `grab`, `release`가 기록됩니다. 피규어는 압력판을 푼 뒤에야 열리는 홀에 있으므로, 압력판 단계 결과에는 영향을 주지 않습니다.
- **예산:** 배치한 모델은 삼각형 약 7.9만 개, 드로우 콜 12개를 더합니다. 경비원(2만)과 탱크(1.9만)가 가장 무거우므로, Quest 프레임이 길어지면 `Militia Guard`나 `Challenger 2 Tank`부터 끄세요.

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
| `duck_play` | 과제 뒤에 오리를 클릭함(답이 아니라 놀이) |
| `swap` | 방이 바뀐 순간(당시 look-dot) |
| `point` | 부호 있는 오차와 반응 시간 |
| `probe` | `yes`(같은 위치임을 알아챔) 또는 `no` |
| `respawn`, `door_open` | 관리용 |
| `guard_hit` / `guard_down` / `guard_up` / `guard_catch_up` / `guard_room_swap` | 경비원. response = 남은 체력. `guard_catch_up`은 보이지 않는 곳에서 발자취 위에 다시 나타날 때. `guard_room_swap`은 그가 서 있는 동안 방이 바뀌어 발자취 위로 물러날 때 |
| `idol_hit` / `idol_destroyed` / `idol_reformed` | 동상(target `idol_rx78`, `idol_nt1`, `idol_gm`) |
| `knocked_down` | 총에 맞아 떨어진 떠다니는 부품 |

## ⚙️ 성능과 편안함

- 입력은 `LateUpdate`에서 프레임당 한 번 읽습니다.
- 물리 질의는 미리 할당한 버퍼와 씬의 `PhysicsScene`을 씁니다.
- 오디오는 절차적 클립 8개를 풀링된 보이스 4개로 재생합니다.
- CSV 기록기는 `StringBuilder` 하나와 64KB 버퍼를 재사용합니다.
- 입장과 재시작 외에는 게임이 카메라를 움직이지 않습니다. 노바는 옆에서 느긋하게 따라오고, 방 교체는 시야 밖에서만 일어납니다.
- 참조 모델은 박스 콜라이더가 있는 정적 메시로, 모두 합쳐 삼각형 약 7.9만 개, 드로우 콜 12개입니다([참조 모델](#-참조-모델) 참고).
