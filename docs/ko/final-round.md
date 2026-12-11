# 최종 라운드 — 규칙, 스타일, 다시 만드는 방법

🌐 [English](../en/final-round.md) · **한국어**

이번 라운드는 제출본에 가까워지기 위한 작업입니다. 아래의 모든 것은 **주어진 에셋만** 사용해 만들었습니다: `[VAMR-BaseResource]` 팩(`Texture/minecraft`), `Models` 폴더, `Sounds` 폴더. `Assets/`로 복사하거나 변환한 파일은 모두 [`docs/asset-sources.csv`](../asset-sources.csv)에 기록되어 있습니다.

## 📏 이번 라운드의 규칙 (계속 지켜 주세요)

1. **주어진 에셋만 사용.** 직접 생성하거나 내려받은 모델, 텍스처, 사운드, 애니메이션은 쓰지 않습니다. 예외는 세 가지이며 모두 주어진 파일에서 만들고 기록합니다: 블록 텍스처로 만든 노멀 맵, 팩의 파티클 시트를 쓴 파티클 효과, 엔진 UI 컴포넌트에 팩의 위젯 스프라이트와 폰트를 입힌 UI. **AI로 생성한(AIGC) 텍스처와 이미지는 쓰지 않습니다.** 편집의 출발점으로 쓰는 것도, 주어진 텍스처를 AI로 업스케일하거나 고친 것도 안 됩니다. 텍스처는 주어진 파일이나 프로젝트 코드(절차적 패턴, 블록 텍스처에서 만든 노멀 맵)에서만 나옵니다. 코드로 조립한 지오메트리(프리미티브, 로우폴리 연못, 로봇 팔, 미터당 UV를 쓴 원기둥)는 에셋이 아니라 프로젝트 코드입니다.
2. **안내 캐릭터는 플레이어를 따라다니지 않습니다.** 안내는 구역마다 하나씩 있는 **벽 고정 단말기**에 표시됩니다. 유일한 예외(2차)는 로비의 **경비원**입니다. 그는 안내자가 아니라 표적입니다. 3차부터는 별관 어디든(복도, 오리 방, 테스트실 포함) 플레이어를 따라오고, 연못은 돌아서 가며, 플레이어를 밀지 않습니다. 그가 서 있는 동안 불가능한 방이 바뀌면, 플레이어가 보지 않는 사이에 플레이어가 지나온 길 위로 물러납니다. 그래서 "다른" 방 안에서 그를 만나는 일은 없습니다.
3. **힌트와 "단계 완료" 신호는 장면 안에 둡니다:** 단말기, 문 위의 레드스톤 램프, 명판(앰버 줄이 있는 어두운 에나멜 판, 콘솔 색상), 소리. 얼굴에 붙어 다니는 패널은 쓰지 않습니다.
4. **UI 스타일은 하나** (아래 표). 90년대 RTS의 느낌만 가져오고, 실제 게임의 로고, 아이콘, 폰트, UI 그림은 베끼지 않습니다.
5. **편안함 우선:** 어떤 효과도 카메라를 움직이거나 흔들지 않고, 시야 전체를 덮는 섬광이 없으며, 떠다니는 물체는 천천히 움직이고, 바닥에 박힌 탱크에 플레이어가 끼지 않습니다.

## 🎨 UI 스타일 규격 (90년대 RTS 콘솔)

| 항목 | 규격 |
|---|---|
| 테두리 | `widgets.png`의 금테 사각형, 9-슬라이스(16 px) |
| 패널 면 | `widgets.png`의 어두운 베벨 바, 9-슬라이스, 불투명도 97 % |
| 헤더 | `widgets.png`의 초록 CRT 띠 + 코드(`TERMINAL A-01`, `ANNEX LINK 07`) |
| 헤더·버튼 폰트 | 팩의 `font/ascii.png`로 만든 비트맵 폰트(8 px 칸, 포인트 샘플링, 3×–4× 정수 배율). 중국어 글자는 **GNU Unifont**(16 px 픽셀 폰트, `Assets/Localization/Fonts/unifont-18.0.02.otf`), 한국어는 바탕체. 각 폰트는 해당 언어를 선택했을 때만 대체 폰트 목록 맨 앞에 놓임 |
| 본문 폰트 | 프로젝트 폰트(VR에서 읽기 쉬움), 한국어는 바탕체 |
| 색 | 형광 초록 `#7DFF6B`(코드), 본문 `#D1F5C7`, 앰버 `#FFB01A`(제목, 힌트 버튼), 경고 빨강 `#E0301F`, 비활성 `#5C5C4F` |
| 버튼 | 기본: 금테 파란 바. 호버/누름: 강철색 바. 비활성: 어두운 바 |
| 램프 | `widgets.png`의 회색(대기), 초록(활성), 빨강 깜빡임(새 메시지, 1.8초) |
| VR 크기 | 단말기 1.6 × 1.0 m, 본문 30 캔버스 단위(6 cm) 이상. 로비 플랫폼 뒤 콘솔 1.2 × 1.15 m, 3.5 m 거리 |
| 소리 | 모든 버튼 `clickbutton`, 토글 `checkbox.wav`, 새 메시지 `note/pling.ogg`, 별관 입장 `gamecreated.wav`, 줍기 `utext`, 클리어 `Succession` |

## 🔊 사운드 대응표

| 이벤트 | 파일 | 2D / 3D | 반복 |
|---|---|---|---|
| 환경음, 로비와 실험실 01 | `aurb01a`, `aurb01b`, `atra01c`, `atra01f`, `gbroamba` | 3D, 주위 3–8 m(음악 슬라이더) | **아니요**: 2.5–6.5초마다 짧은 소리 하나, 같은 소리 연속 없음, 긴 무음 없음(3차) |
| 환경음, 실험실 02 숲 | `abirj01a–c`, `abirm01a` | 위와 같음 | 아니요 |
| 환경음, 실험실 03 / 04 | `atra01c–f` / `atra01d`, `atra01e`, `aurb01b`, `gbroamba` | 위와 같음 | 아니요 |
| 환경음, 별관 | `gbroamba`, `aurb01a`, `aurb01b`, `atra01c`, `atra01f` | 위와 같음 | 아니요 |
| 로비 코어 낙뢰 | `fire/ignite` | 3D | 아니요 |
| 로비 코어 천둥(35–70초마다, 작게) | `ambient/weather/thunder1, 3` | 3D | 아니요 |
| 로비 물방울 | `minecraft ambient/cave/cave1,3,7,11` | 3D, 14–30초마다 | 아니요 |
| 탱크 폭발 | `vgendiea`, `random/explode1–4` | 3D | 아니요 |
| 신관 | `random/fuse` | 3D | 아니요 |
| 총(4차: 총마다 소리 하나) | AK-12 `Machinegun02`, T24 `machinegun`, AK-47 `AK`, NT-1 개틀링 `laser`, NT-1 빔 라이플 `laserAssultRifle` | 3D | 아니요 |
| 격투 타격 | `damage/hit1–3`, `igimob/igimof`, `random/lever`. 병사의 마지막 한 대 `Hurt01`, 쓰러질 때 `Hitdown` | 3D | 아니요 |
| 조각상 피격 / 폭파 | `random/lever`(쨍) / `explosion01–03` | 3D | 아니요 |
| 경비원 피격 / 마지막 한 대 / 쓰러짐 | `igimob/igimof`, `damage/hit1–3` / `Hurt01` / `Hitdown` | 3D | 아니요 |
| 낚싯대 던지기/틱/물보라/낚음 | `random/bow`, `random/click`, `liquid/splash`, `random/orb` | 3D | 아니요 |
| 연못에 무언가 떨어짐 | `liquid/splash`, `splash1`, `splash2` + 물보라 파티클 | 3D | 아니요 |
| 줍기(낚싯대, 소총, 상자, 열쇠) | `utext` | 3D | 아니요 |
| 모든 버튼(로비 메뉴, 단말기, 거치대) | `clickbutton` | 2D / 3D | 아니요 |
| 실험실이나 별관 클리어 | `Succession` | 2D | 아니요 |
| 오리 "꽥" | `mob/villager/haggle1–3` | 3D | 아니요 |
| 오답(슬롯, 오리) | `failed` | 3D | 아니요 |
| 로비 파티 비트(별관 클리어 후) | `note/bass`, `random/click`, `note/pling` | 무대에서 3D | 로비에 올 때마다 75초 |

`Sounds/`의 `.ogg`는 Unity가 가져올 수 없는 Ogg **Opus**입니다. `Tools/import_final_round_assets.py`가 소리는 그대로 두고 컨테이너만 WAV로 바꿉니다(ffmpeg).

## 🧱 텍스처 팔레트 (3차)

모두 주어진 팩(`Texture/minecraft`)에서 가져와 픽셀 패스(`DEPTHLAB ▸ Pixel Textures`)가 적용합니다. "그림" 텍스처는 면마다 한 번씩 매핑되고 원래 색을 유지합니다. 나머지는 1미터마다 한 번 반복됩니다.

| 위치 | 팩 텍스처 |
|---|---|
| 실험실 02 수관, 가까운 것 / 중간·먼 것 | `leaves_oak_opaque`를 `#135A66`으로 100 % 착색 / `leaves_spruce_opaque`(100 % 착색) |
| 실험실 02 줄기 / 바닥 | `log_birch` / `dirt_podzol_top` |
| 별관 방 A(오리) / 방 B(테스트) | `sandstone_normal` / `prismarine_bricks` |
| 그 밖의 바닥(실험실, 별관) | `stone_diorite_smooth`, 예전 석재 벽돌보다 밝음 |
| 상자 | `woodenbox`(그림) |
| 신관 탱크 | 위에 묶인 `tnt_side` 화약통(그림) |
| 테스트실에서 폭파되는 벽 마개 | `stonebrick_cracked` |
| 실험실 04 수신기 / 발광기 | 수신기 뒤의 `dispenser_front_horizontal` 눈 / 발광기 뒤의 빛나는 `glowstone_top`(그림) |
| 단말기 외장 / 스피커 | `command_block_front` / `noteblock`(그림) |
| 열쇠 슬롯 | `stonebackground`(그림) |
| 로비와 홀의 포스터 | `hay_block_side` "WANTED" 전단(그림) |
| 노멀 맵 | 팩의 `stone_n`, `planks_oak_n`(팩은 DirectX 규약이라 초록 채널을 뒤집음). 나머지는 전처럼 색 텍스처에서 생성 |
| VR 편의 비네트 | `misc/vignette`(밝기 × 2.4를 불투명도로), 스틱으로 이동하거나 회전할 때만 |

## 🎉 로비의 사람들 (3차)

- `Models/Man`의 새 병사 네 명(`ENG_infantry`, `ENG_light_infantry`, 해병 제복 `tno_ENG_marine_diffuse`를 입은 `ENG_marine`, `ENG_air_assault`)을 각자의 골격으로 스키닝하고 코드로 자세를 잡습니다. 두 명은 로봇 격투를 응원하고, 한 명은 왼쪽을 순찰하며, 한 명은 별관 콘솔 옆에서 플레이어가 다가오면 경례합니다.
- 격투에 라운드가 생겼습니다. 병사의 체력은 3입니다. 체력을 1로 만드는 로봇의 타격에 `Hurt01`, 다음 타격에 쓰러지며(착지할 때 `Hitdown`), 일어나면 다시 시작합니다.
- 별관을 클리어하면 모두(로봇, 격투 병사, 새 병사 네 명, 비번인 별관 경비원)가 **로비 왼쪽의 나무 무대**에서 팩의 음표 소리로 만든 비트에 맞춰 춤춥니다. 이번 세션에만 해당하며, 새 세션은 조용한 로비로 시작합니다.
- 나머지 새 모델: 바위 돔에서 비스듬히 솟은 빅벤(오른쪽 뒤), 바닥에 머리부터 처박힌 Type 20(오른쪽 앞), 오른쪽 벽에 처박힌 Sd.Kfz. 234.

## 🔧 별관 수정 사항 (3차)

| 메모 | 원인 | 수정 |
|---|---|---|
| PROB11: 탱크에 올라가면 내려오지 않음 | 씬의 플레이어 리그에 중력 컴포넌트(`DepthLabPlayerSafety`)가 처음부터 없어서 캡슐이 옆으로만 움직였습니다 | 별관(자유 이동)에서만 중력을 켭니다. 로비의 원형 도착 플랫폼은 높이가 0.3 m로 캡슐이 오를 수 있는 단차보다 높아서, 로비에 중력을 켜면 튜토리얼 중 플랫폼 옆에 갇힐 수 있습니다. `R`을 누르면 마지막으로 서 있던 바닥으로 돌아갑니다 |
| 로봇 팔이 바닥에 서 있음 | 서 있는 터미널에 바닥 팔이 달려 있었습니다 | 팔이 천장에 매달리고(판, 터렛, 하강 봉, 관절 3개) 화면을 천천히 플레이어 쪽으로 돌립니다 |
| PROB14: 경비원이 연못에 갇힘, 물보라 없음 | 연못에 접근 금지 영역이 없었고 수면을 감시하는 것도 없었습니다 | 경비원은 둑을 돌아서 걷고, 물에 떨어지는 것은 모두 물보라(파티클과 `liquid_splash`)를 냅니다 |
| PROB17: 경비원이 오리 방과 복도에 들어오지 않음 | 허용 구역에 빠져 있었습니다 | 모든 구역으로 따라오며, 방 A/B가 바뀌면 플레이어가 지나간 길 위로 옮겨집니다 |
| PROB19: 마지막 단계에 낚싯대가 없음 | 낚싯대가 홀의 거치대에 남아 있었습니다 | 마지막 단계가 시작되면 퀴즈 방의 두 번째 거치대에 낚싯대가 놓입니다 |
| PROB20: 소총을 든 채 로비로 돌아옴 | 클리어할 때 손의 물건을 정리하지 않았습니다 | 클리어하거나 별관을 나가면 양손을 비우고 낚싯대와 소총을 제자리에 돌려놓습니다 |
| 오리: 정답 후 놀 수 없고 목적이 불분명 | 과제가 문장 한 줄로 끝났습니다 | 정답을 맞히면 오리들이 작은 것부터 큰 것 순으로 한 줄로 서서 크기 차이를 직접 보여 주고, 이후 클릭할 때마다 꽥 하고 뜁니다 |

## 🪧 4차 (2026-12-11)

| 메모 | 변경 |
|---|---|
| 안내판이 너무 크고 눈에 띄어 플레이를 방해함 | 별관의 모든 안내판을 원래 크기의 45 %로 줄이고 글자를 어둡게, 위쪽 선을 가늘고 어둡게 했습니다. 지시 사항은 여전히 벽 터미널에 나옵니다 |
| 벽의 방향 안내 | 홀과 복도 벽에 차분한 호박색 화살표를 붙였습니다(불가능한 방과 함께 바뀌는 벽에는 붙이지 않음). 각 묶음은 필요할 때만 보입니다: 로비 → 홀 문, 홀 → 열쇠 선반, 열쇠를 꺼낸 뒤 홀 → 복도 문, 복도 → 오리 방, 그다음 U자로 돌아 다른 문까지, 테스트실에서는 → 막힌 출구 |
| 작은 탱크 위에 왜 폭탄이 있나? | 화약통을 없앴습니다. 이제 탱크는 여러 이상한 물건 중 하나일 뿐입니다. 낚아도 바로 터지지 않고, **손까지 감아 오면** 0.5초 동안 맥동한 뒤 폭발합니다(총으로 쏘면 여전히 바로 폭발) |
| 마지막 단계에서 총으로 탱크를 쏘면 진행이 막힘 | 두 가지 구멍을 막았습니다. 가리키기 답으로 피날레가 시작되기 전에 피날레 탱크를 터뜨리면 4초 뒤 다시 나타납니다(전에는 사라진 채로 남아 출구가 영영 열리지 않았음). 그리고 출구에 박힌 탱크가 총에 맞습니다. 피날레 중 세 번 맞히면 탱크와 벽 마개가 날아갑니다 |
| 무기 소리 | AK-12(첫 번째 총) `Machinegun02`, 새 **T24**(AK-12 옆 두 번째 거치대) `machinegun`, AK-47 `AK`, NT-1의 3연장 개틀링 `laser`, 건담의 빔 라이플 `laserAssultRifle`. 개틀링과 빔 라이플도 낚아 내리면 쏠 수 있는 총이 되며, 사람이 들 수 있는 크기로 줄어듭니다 |
| 허브 하늘의 비행기 | **Tu-22**가 허브 벽 위의 열린 하늘을 돕니다. 그 옆에는 T자 자세로 엎드려 나는 윙맨이 있으며, 허브가 보일 때마다 병사 8명 중 한 명이 무작위로 뽑힙니다 |
| 새 사람 모델 | **투르크멘** 병사 두 명(보병, 기병)이 허브 왼쪽에서 수다를 떱니다(파티 중에도 계속). **실험실 02**에서는 병사 8명 중 무작위 4명이 팔을 퍼덕이며 나무 위를 새처럼 납니다 |
| 새로 받은 파일 | `Models/Plane/TU22`, `Models/Man/Turkmen_*`(스킨 포함), `Models/Weapon/T24_weapon`, `Models/Buildings/forbiddencity`(변환만, 아직 배치 안 함), 사운드 `AK`, `laser`, `laserAssultRifle`, `negative`(변환만, `negative`는 아직 사용 안 함). 모두 [asset-sources.csv](../asset-sources.csv)에 기록 |

## 📸 검토 스크린샷 (데스크톱 에디터)

<table>
  <tr>
    <td width="50%"><img src="../images/final-round/01-hub-front.png" alt="hub"></td>
    <td width="50%"><img src="../images/final-round/07-hall-north.png" alt="hall"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/10-hall-explosion.png" alt="explosion"></td>
    <td width="50%"><img src="../images/final-round/18-finale-breach.png" alt="finale"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/36-hub-party.png" alt="hub party after clearing"></td>
    <td width="50%"><img src="../images/final-round/41-duck-reveal.png" alt="ducks lined up smallest to largest"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/24-terminal-robot-arm.png" alt="terminal on a ceiling arm"></td>
    <td width="50%"><img src="../images/final-round/40-pond-splash.png" alt="pond"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/42-hub-chinese-unifont.png" alt="hub menu in Chinese, GNU Unifont"></td>
    <td width="50%"><img src="../images/final-round/30-tank-turret-view.png" alt="on the tank turret"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/43-menu-language-button.png" alt="main menu with the LANGUAGE button under the chapter cards"></td>
    <td width="50%"><img src="../images/final-round/44-hub-sky-flight.png" alt="the Tu-22 and its T-posing wingman over the hub"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/45-lab02-human-birds.png" alt="soldiers flying like birds in Lab 02"></td>
    <td width="50%"><img src="../images/final-round/50-hub-turkmen.png" alt="the two Turkmen soldiers chatting in the hub"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/46-lobby-arrows.png" alt="arrows on the lobby wall pointing at the hall door, smaller signs"></td>
    <td width="50%"><img src="../images/final-round/48-corridor-arrows.png" alt="arrows in the corridor"></td>
  </tr>
  <tr>
    <td width="50%"><img src="../images/final-round/47-weapon-stands.png" alt="the AK-12 and T24 stands"></td>
    <td width="50%"><img src="../images/final-round/49-finale-jam-shot.png" alt="three shots blow the jammed tank out of the exit"></td>
  </tr>
</table>

## 🔁 다시 만들기

| 메뉴 | 하는 일 |
|---|---|
| DEPTHLAB ▸ Final Round ▸ Apply All (Open Scene) | 로비 벽, 격투, 로비 소품과 환경음, 별관 재생성, 반사 규칙, z-파이팅 수정과 점검. 여러 번 실행해도 안전 |
| DEPTHLAB ▸ Final Round ▸ Play-Mode Review (Screenshots + Checks) | 장면을 플레이하며 `Logs/FinalRoundReview.txt`와 `docs/images/final-round/*.png`를 저장 |

지오메트리를 바꾼 뒤에는 Console에서 **0 visible z-fighting pairs**를 확인하세요.

## 🥽 Meta Quest 3 빌드와 설치

| 단계 | 방법 |
|---|---|
| 1. 패키지(한 번) | **DEPTHLAB ▸ Quest ▸ 1. Add OpenXR Packages**(OpenXR 1.19가 XR Plug-in Management 4.7을 함께 설치) |
| 2. 설정 | **DEPTHLAB ▸ Quest ▸ 2. Configure for Meta Quest**: Android에만 OpenXR, Meta Quest 지원과 Touch / Touch Plus / Touch Pro 프로필, 멀티뷰, Vulkan, ASTC, IL2CPP ARM64, API 32–34, 패키지 `com.depthlab.vamr`. Windows에는 XR 로더 없음 |
| 3. APK | **DEPTHLAB ▸ Quest ▸ 3. Build Quest APK** → `Builds/Quest/DepthLab-Quest.apk`(약 77 MB, git 제외). 개발 PC는 Windows 긴 경로가 꺼져 있으므로 짧은 드라이브 문자로 빌드: `subst Q: "<프로젝트 폴더>"`, `Q:\` 열기, 빌드, 그다음 `subst Q: /D` |
| 4. 헤드셋 | Meta 개발자 계정 → Meta Horizon 휴대폰 앱에서 개발자 모드 → USB-C 케이블 → 헤드셋 안에서 USB 디버깅 허용 |
| 5. 설치 | `adb install -r Builds/Quest/DepthLab-Quest.apk`(adb는 Unity의 `AndroidPlayer/SDK/platform-tools`에 있음). 앱은 **라이브러리 ▸ 알 수 없는 출처**에 "My project"로 표시 |
| 5b. adb 없이 설치 | Windows에 헤드셋의 Link 인터페이스만 보이고 ADB 인터페이스가 없으면, 헤드셋에서 파일 접근을 허용하고 APK를 **Download** 폴더에 복사한 뒤 헤드셋에서 AnExplorer 파일 관리자(Horizon Store) ▸ Download ▸ APK 탭 ▸ 시스템 파일에서 다시 탭 ▸ 설치 / 업데이트. 개발자 모드가 켜져 있어야 합니다 |
| 6. 로그 | 플레이 중 `adb logcat -s Unity`. adb가 없으면 Quest 빌드가 `Android/data/com.depthlab.vamr/files/depthlab-quest-log.txt`(XR 장치, 머리·컨트롤러 자세, 경고와 오류)를 남기며 USB 파일 전송으로 읽을 수 있습니다. 텔레메트리 파일은 별관 문서 참고 |

2026-12-10에 6000.6.8f1 에디터에 Unity Android 모듈(Android Build Support, OpenJDK 17, SDK/NDK r27c)을 추가했습니다.

**헤드셋에서 달라지는 점.** 빌드 단계 `DepthLabQuestBuildFixes`는 Android 빌드에서만 실행됩니다(에디터 씬과 데스크톱 빌드는 그대로).

| 변경 | 이유 |
|---|---|
| XR Device Simulator 제거 | 스크립트는 꺼져 있었지만 장치 관리자는 씬에서 켜진 채였습니다. 헤드셋에서 실제 HMD를 Input System에서 지우고 멈춘 가상 장치를 추가해, 머리를 돌려도 화면이 따라오지 않았고(어지러움) 레이가 고정되어 메뉴를 누를 수 없었습니다. 첫 Quest 3 테스트에서 발견 |
| 컨트롤러가 조준(aim) 자세를 따름 | 레이가 그립 방향이 아니라 컨트롤러가 가리키는 방향으로 나갑니다(Meta 기본 메뉴와 같음) |
| 레이로 그립 잡기 | 팔이 닿지 않는 물체도 잡을 수 있습니다. 트리거는 계속 UI 클릭이며, XR Interaction Group이 손의 직접 잡기를 레이보다 우선합니다 |

모든 플랫폼 공통: 메인 메뉴의 네 챕터 카드 아래 **LANGUAGE** 버튼(헤드셋에는 <kbd>L</kbd> 키가 없음), 허브에서도 VR 스틱 이동과 스냅 회전, 낚싯대는 트리거를 누르고 있는 동안 충전(틱 소리와 점점 강해지는 진동)되며 휘두르면 더 멀리 던집니다.

## 🥽 헤드셋 테스트 체크리스트

| # | 할 일 | 기대 결과 |
|---|---|---|
| 1 | 로비에서 시작해 둘러보기 | 벽돌 벽, 글자 비 없음. 오른쪽에서 로봇과 병사가 싸움. 왼쪽 벽에 탱크가 박혀 있음. 머리 위로 부품이 천천히 떠다님. 바닥에 거울 같은 반사 없음 |
| 2 | 뒤로 돌기 | 플랫폼 뒤 금속 받침대 위의 별관 콘솔. 읽을 수 있고 레이에 버튼이 반응 |
| 3 | 별관 입장 | 로비 단말기에 첫 안내, 램프 깜빡임, 짧은 비프음. 따라오는 로봇 없음 |
| 4 | 낚시 홀로 걸어간 뒤 처박힌 탱크의 포신을 따라 올라가기 | 홀 단말기 갱신. 물이 움직이는 로우폴리 연못. 포신을 따라 포탑 위로 걸어 올라감(약 34°, 걸림 없음). 거기서 열쇠에 낚싯줄을 던질 수 있음 |
| 5 | 모빌슈트 조각상을 본 뒤 여덟 번 쏘기 | 빛나는 받침대 위에 떠서 천천히 돌고 후광이 있음. 카메라 흔들림 없이 산산조각 나고 약 15초 뒤 다시 생김 |
| 6 | 소총(낚싯대 거치대 오른쪽)을 들고 상자를 쏘기, 이어서 옆 거치대의 T24 | 총구 섬광, 총소리(AK-12 `Machinegun02`, T24 `machinegun`), 컨트롤러 진동, 상자가 밀려남. 시야는 움직이지 않음 |
| 7 | B/Y 누르기 | 소총이 떨어짐. 클릭하면 다시 집음 |
| 8 | 낚싯대를 들고 B/Y 두 번(잡은 것, 그다음 낚싯대) | 낚싯대가 떨어짐. 클릭으로 다시 집음. 닿지 않는 곳에 떨어지면 약 2초 뒤 거치대로 돌아옴 |
| 9 | 연못의 작은 탱크에 던져서 손까지 감아 오기 | 걸렸을 때는 아무 일도 없음. 손에 닿으면 신관 소리, 맥동, 약 0.5초 뒤 폭발, 주변 소품이 날아감, 화면 흔들림·눈부신 섬광 없음. 약 10초 뒤 다시 나타남 |
| 10 | 압력판 → 낚시 → 슬롯 → 오리 → 걷기 → 가리키기 완료 | 문이 열릴 때마다 문 위 램프가 초록으로 켜짐 |
| 11 | 테스트실 바닥 웅덩이의 탱크를 손까지 감아 오기(또는 출구에 박힌 탱크를 세 번 쏘기) | 출구를 막은 탱크와 벽 마개가 날아감. 구멍으로 나가면 처음 복도. 별관 종료 |
| 12a | 로비에서 경비원에게서 멀어진 뒤 쏘기 | 적당한 거리를 두고 따라오고, 맞을 때마다 빨갛게 번쩍이며 다섯 번 맞으면 쓰러짐. 약 12초 뒤 일어남 |
| 12b | 떠다니는 AK-47에 던져서 감아 오기, 이어서 떠다니는 개틀링과 빔 라이플 | 낚싯대는 거치대로 돌아가고 총이 손에 들려 바로 쏠 수 있음(`AK`, `laser`, `laserAssultRifle`) |
| 12c | 로비에서 코어를 1분쯤 보기 | 번개가 튀고 내리치며 그 빛이 로비를 비춤. 시야 전체가 번쩍이지 않음 |
| 13 | 오리 방에서 가장 큰 오리를 고른 뒤 오리들을 클릭 | 오리들이 난간 뒤로 뒤뚱뒤뚱 걸어와 작은 것부터 큰 것 순으로 한 줄로 섬(마지막이 첫째의 거의 세 배). 클릭할 때마다 꽥 하고 폴짝 |
| 14 | 경비원을 뒤에 두고 복도와 방을 걷기 | 복도, 오리 방, 테스트실까지 따라오고 연못은 돌아서 감. 물에 떨어진 것은 물보라가 튐 |
| 15 | 마지막 관문 시작 | 낚싯대가 테스트실 거치대에 놓여 있음 |
| 16 | 소총을 든 채로 별관 클리어 | 로비에 돌아오면 손이 비어 있음. 모두가 왼쪽 무대에서 춤춤 |
| 17 | 탱크 위로 올라간 뒤 가장자리로 걸어 나가기 | 매번 바닥으로 떨어짐. 서쪽만은 차체가 홀 벽에 닿아 있어 벽에 막혀 탱크 위에 머물며, 동쪽으로 되돌아가면 내려옴 |
| 18 | VR에서 스틱으로 이동·회전 | 시야 가장자리가 잠깐 어두워지고 멈추면 사라짐 |
| 19 | 벽의 화살표만 따라 별관 걷기 | 로비에서 홀, 열쇠, 복도, 오리 방, U자 복도를 거쳐 테스트실 출구까지 안내함. 지금 과제에서 아직 닫힌 문을 가리키는 화살표는 없음 |
| 20 | 허브에서 위를 보기 | Tu-22가 벽 위를 돌고 옆에 T자 자세의 병사가 날아감(들를 때마다 다른 병사일 수 있음) |
| 21 | 실험실 02를 시작하고 위를 보기 | 병사 네 명이 새처럼 퍼덕이며 나무 위를 남. 숨은 길 퍼즐은 그대로 동작 |
| 12 | 전체 | 편안함(어지럼 없음), 글자 가독성, 음량 균형: **헤드셋에서만 확인 가능, 시뮬레이터로는 테스트 불가** |

## ⚖️ 에셋 참고

- 마인크래프트 텍스처와 사운드는 리소스 팩에서 왔으며 Mojang 약관상 게임 밖 사용에 제한이 있습니다. 수업용으로는 괜찮지만 공개 배포 전에는 확인하세요.
- `Sounds/`의 일부 파일은 1990년대 RTS 게임 사운드와 같은 이름 규칙을 씁니다. 상용 게임에서 가져온 것이라면 공개 배포하지 말고 먼저 교체하세요.
- UI는 90년대 RTS 콘솔의 *느낌*만 가져왔으며, 어떤 게임의 로고, 아이콘, 폰트, 그림도 쓰지 않았습니다.
- 3차: 프로젝트 소유자가 이 프로젝트는 내부(수업)용이라고 확인했습니다. 위의 라이선스 제한은 기록해 두되 진행을 막지 않습니다.
- 중국어 UI 폰트: **GNU Unifont 18.0.02**. 사용자 승인(2026-12-10)을 받아 unifoundry.com에서 내려받았고, 수정 없이 라이선스 메모(SIL OFL 1.1, 또는 폰트 임베딩 예외가 있는 GPL-2+)와 함께 `Assets/Localization/Fonts/`에 두었습니다. 설치된 시스템 폰트에서 읽는 바탕체(Windows 폰트)와 달리 프로젝트에 포함됩니다.
