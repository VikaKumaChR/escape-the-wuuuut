<p align="center">
  <img src="docs/images/hero.png" alt="왜곡된 공간 탈출 — 깊이 지각을 배우는 VR 실험실 DepthLab" width="100%">
</p>

<p align="center">
  <a href="README.md">English</a> · <b>한국어</b>
</p>

<p align="center">
  <img alt="Unity 6000.6.8f1" src="https://img.shields.io/badge/Unity-6000.6.8f1-111111?logo=unity&logoColor=white">
  <img alt="URP 17.6" src="https://img.shields.io/badge/URP-17.6-2f6fde">
  <img alt="XR Interaction Toolkit 3.3.2" src="https://img.shields.io/badge/XR%20Interaction%20Toolkit-3.3.2-00a3c4">
  <img alt="Input System 1.20.1" src="https://img.shields.io/badge/Input%20System-1.20.1-6e40c9">
  <img alt="UI 언어" src="https://img.shields.io/badge/UI-EN%20%7C%20%ED%95%9C%EA%B5%AD%EC%96%B4%20%7C%20%E4%B8%AD%E6%96%87-2ea44f">
  <img alt="상태" src="https://img.shields.io/badge/status-midterm%20prototype-f0883e">
</p>

**왜곡된 공간 탈출(Escape the Distorted Space)**은 **VAMR(가상·증강·혼합 현실)** 수업 중간 과제로 Unity 6에서 만든 VR 지각 실험실입니다.
짧은 실험실 네 곳을 차례로 지나가며, 뇌가 깊이를 판단할 때 쓰는 단서를 직접 손으로 푸는 퍼즐로 체험하고, 그 단서가 어떻게 속을 수 있는지도 확인합니다.

> [!NOTE]
> 게임은 **데스크톱 미리보기**(Unity 에디터에서 키보드 + 마우스)로 실행되며, 2026-12-10부터 **Meta Quest 3용 APK**(OpenXR, Android)로도 빌드됩니다. 같은 날 Quest 3에서 처음 플레이했으며, APK는 각 [GitHub 릴리스](https://github.com/VikaKumaChR/escape-the-wuuuut/releases)에 첨부됩니다.

## ✨ 주요 특징

<table>
  <tr>
    <td width="64"><img src="docs/images/icons/observe.png" width="48" alt=""></td>
    <td><b>직접 해 보며 배우기.</b> 양안 시차, 운동 시차, 폰조·뮐러-라이어 착시, 반사를 각각 손과 시점으로 푸는 퍼즐로 만들었습니다.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/play.png" width="48" alt=""></td>
    <td><b>VR 우선 상호작용.</b> 머리를 따라오지 않는 월드 스페이스 UI, 눌러서 확정하는 버튼, 스냅 회전과 단계 이동, 머리 추적을 유지하는 일시정지.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/hint.png" width="48" alt=""></td>
    <td><b>로봇 가이드 노바.</b> 진행 상황과 실수에 반응하고, 요청하면 목표를 다시 알려 주며 힌트도 줍니다(힌트는 감점).</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/complete.png" width="48" alt=""></td>
    <td><b>점수와 진행.</b> 시간, 실수, 힌트, 재시도로 실험실마다 별 최대 3개. 실험실은 순서대로 열리고 최고 기록이 저장됩니다.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/door.png" width="48" alt=""></td>
    <td><b>3개 언어.</b> 검토하기 쉬운 <a href="Assets/Localization/Data/strings.csv">문자열 표</a> 하나로 English, 한국어, 中文 지원. 게임 중 <kbd>L</kbd>로 전환합니다.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/reset.png" width="48" alt=""></td>
    <td><b>반복 개발에 적합.</b> 에디터 씬 빌더, 테스트 파일 14개, 현지화용 <i>Report Untranslated Scene Text</i> 도구.</td>
  </tr>
</table>

## 🧪 네 개의 실험실

<p align="center"><img src="docs/images/chapters.png" alt="01 시차의 방, 02 패럴랙스 숲, 03 착시의 회랑, 04 빛의 미로" width="100%"></p>

| # | 실험실 | 배우는 것 | 하는 일 |
|---|---|---|---|
| 01 | **시차의 방** | 양안 시차 | 서로 다른 세 깊이에 있는 와이어프레임 목표에 컬러 도형 세 개를 넣습니다. |
| 02 | **패럴랙스 숲** | 운동 시차 | 왼쪽, 오른쪽 순서로 관찰하면 가까운 나뭇잎이 먼 나뭇잎보다 많이 움직이며 숨은 발판 길이 드러납니다. |
| 03 | **착시의 회랑** | 폰조·뮐러-라이어 착시 | 두 정육면체와 두 선분이 정말 다른지 판단한 뒤, 배경이 왜 눈을 속였는지 확인합니다. |
| 04 | **빛의 미로** | 반사와 재질 | 광원을 맞추고 거울을 돌려 반사광이 수신기에 고정되게 합니다. |

전체 조작법과 공략(스포일러): **[플레이 방법](docs/ko/how-to-play.md)**.

## 📸 스크린샷

Unity에서 *Tools › Distorted Space › Localization › Capture UI Screenshots*로 자동 캡처한 주요 화면(세 언어):

<p align="center"><img src="docs/images/screens/compare-grid.png" alt="메인 메뉴, 챕터 선택, 설정, 튜토리얼, 실험실 01을 영어·한국어·중국어로 캡처한 화면" width="100%"></p>

<table>
  <tr>
    <td width="50%"><img src="docs/images/screens/menu-ko.png" alt="한국어 메인 메뉴"></td>
    <td width="50%"><img src="docs/images/screens/lab01-ko.png" alt="한국어로 표시된 실험실 01의 HUD와 노바"></td>
  </tr>
  <tr>
    <td align="center">메인 메뉴 · 한국어</td>
    <td align="center">실험실 01 · 한국어</td>
  </tr>
</table>

## 🚀 빠른 시작

1. Unity Hub로 **Unity 6000.6.8f1**을 설치합니다(다른 버전은 프로젝트 업그레이드를 요구합니다).
2. 저장소를 클론합니다. **Windows에서는 `C:\dev\`처럼 짧은 경로에 클론하세요.** 프로젝트가 깊은 폴더 안에 있으면 Unity 패키지 경로가 260자 제한을 넘습니다.
   ```bash
   git clone https://github.com/VikaKumaChR/escape-the-wuuuut.git
   ```
3. Unity Hub › **Add › Add project from disk**로 폴더를 엽니다. 첫 임포트에는 몇 분이 걸립니다.
4. Unity가 **`Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity`**를 자동으로 엽니다(빈 *Untitled* 씬이 보이면 Project 창에서 이 씬을 더블클릭하세요). **▶ Play**를 누른 뒤 **Game** 뷰 안을 클릭합니다.
5. <kbd>L</kbd>을 누르면 **English → 한국어 → 中文** 순으로 바뀝니다.

## 🎮 조작법

| 동작 | 데스크톱 미리보기 | Meta Quest 3 |
|---|---|---|
| 둘러보기 | <kbd>마우스 오른쪽</kbd> 유지 + 마우스 이동 | 머리 돌리기 |
| 이동 / 회전(허브 포함) | <kbd>W</kbd><kbd>A</kbd><kbd>S</kbd><kbd>D</kbd> / <kbd>Q</kbd><kbd>E</kbd> | 왼쪽 스틱 / 오른쪽 스틱(30° 스냅) |
| 버튼 누르기 | <kbd>마우스 왼쪽</kbd> 클릭 | 레이 + 트리거 |
| 잡기·옮기기·놓기 | 컬러 물체 위에서 <kbd>마우스 왼쪽</kbd> 유지 · 휠 = 거리 | 레이로 가리키거나 손으로 닿은 채 그립 유지 |
| 낚싯대 | <kbd>마우스 왼쪽</kbd>을 눌러 충전, 놓으면 던지기 · 휠 / <kbd>Space</kbd> 감기 · <kbd>F</kbd> 내려놓기 | 트리거를 눌러 충전(진동이 점점 강해짐), 놓으면 던지기, 휘두르면 더 멀리 · 손목 비틀기 또는 A/X 유지로 감기 · B/Y 내려놓기 |
| 일시정지 | <kbd>Esc</kbd> | 왼쪽 메뉴 버튼 |
| 끼임 해제 / 언어 | <kbd>R</kbd> / <kbd>L</kbd> 또는 메인 메뉴의 **LANGUAGE** | — / 메인 메뉴의 **LANGUAGE** |

## 🧭 게임 흐름

```mermaid
flowchart LR
    MENU([메인 메뉴]) --> TUT[튜토리얼<br/>7단계 연습]
    TUT --> MENU
    MENU --> L1[01 시차의 방<br/>양안 시차]
    L1 --> L2[02 패럴랙스 숲<br/>운동 시차]
    L2 --> L3[03 착시의 회랑<br/>폰조 · 뮐러-라이어]
    L3 --> L4[04 빛의 미로<br/>반사 · 재질]
    L4 --> FIN([최종 요약<br/>별 · 최고 기록])
    L1 & L2 & L3 & L4 -. Esc .-> PAUSE[일시정지 · 설정]
```

## 🏗️ 구조

```mermaid
flowchart TB
    subgraph RT["런타임 어셈블리"]
        LOC["DistortedSpace.Localization<br/>Loc API · 문자열 표 · 대체 폰트"]
        TS["TwistedSpace.Runtime<br/>강제 원근 퍼즐 · XR 월드 스페이스 패널"]
        DL["DepthLab.Runtime<br/>앱 흐름 · 4개 챕터 · HUD · 노바 · 설정"]
    end
    subgraph ED["에디터 어셈블리"]
        DLE["DepthLab.Editor<br/>씬 빌더·업그레이드"]
        TSE["TwistedSpace.Editor<br/>XR 리그·데모 빌더"]
        LOCE["DistortedSpace.Localization.Editor<br/>Tools 메뉴"]
    end
    CSV[("strings.csv<br/>zh · en · ko")]
    DL --> TS --> LOC
    DL --> LOC --> CSV
    DLE --> DL
    TSE --> TS
    LOCE --> LOC
```

<details>
<summary><b>📁 프로젝트 구조</b></summary>

```text
Assets/
├─ DepthLab/          현재 게임: 앱 흐름, 4개 챕터, HUD, 노바 가이드, 설정
│  ├─ Runtime/        게임 플레이 스크립트          (DepthLab.Runtime)
│  ├─ Editor/         씬 빌더와 일회성 업그레이드 스크립트
│  ├─ Generated/      절차적으로 생성한 메시, 머티리얼, 오디오, 폰트 아틀라스
│  ├─ Nova/, UI/      프리팹
│  └─ Tests/          에디트 모드 테스트
├─ TwistedSpace/      초기 프로토타입: 강제 원근 퍼즐, XR 패널, 시뮬레이터 리그
├─ Localization/      영어·한국어·중국어 문자열 표와 런타임
├─ Samples/           XR Device Simulator 샘플(XRI 3.3.2)
└─ Scenes/            수정하지 않은 SampleScene
docs/                 2개 언어 문서(en/, ko/), 용어집, 이미지
```
</details>

## 🌐 언어

메뉴, HUD, 튜토리얼, 챕터 목표, 힌트, 노바의 대사까지 플레이어에게 보이는 모든 문자열을 **영어, 한국어, 중국어**로 제공합니다.
중국어가 원문(키)으로 유지되므로 씬은 하나도 바꿀 필요가 없었습니다. 한국어는 **바탕(Batang)** 체로 표시됩니다. 실행 시 Windows에 설치된 폰트에서 읽어 오며(이 저장소에는 없음), 바탕체가 없으면 프로젝트에 포함된 Noto Sans CJK로 표시됩니다.
동작 방식과 번역 수정 방법: **[현지화 가이드](docs/ko/localization.md)**.

## ⚠️ 알려진 문제

- **Quest 빌드** — OpenXR(Meta Quest 지원, Touch 컨트롤러 프로필)은 Android에만 설정되어 있고, 데스크톱 미리보기에는 XR 로더가 없습니다. 헤드 트래킹, 레이, 메뉴는 Quest 3에서 확인했고, 전체 테스트 체크리스트와 72 fps는 아직 남아 있습니다. adb가 헤드셋을 인식하지 못하면 APK를 헤드셋의 Download 폴더에 복사한 뒤 파일 관리자로 설치하세요([Quest 섹션](docs/ko/final-round.md#-meta-quest-3-빌드와-설치) 참고).
- **Windows 경로 길이** — 프로젝트 폴더가 너무 깊으면 일부 에디터 창(Input Actions 편집기, Render Pipeline Converter)이 오류를 냅니다. 짧은 경로를 사용하세요.
- **기존 테스트 실패** — EditMode 172/195, PlayMode 19/61 통과. 실패한 테스트는 모두 처음 가져온 원본에서도 똑같이 실패합니다(현지화 전후로 두 테스트 묶음을 모두 실행해 확인). [개발 계획](docs/ko/dev-plan.md)의 T12, T19를 참고하세요.
- **Unity Cloud 연결** — 프로젝트가 아직 원작자의 Unity Cloud 프로젝트에 연결되어 있어 시작할 때 무해한 403 오류가 기록됩니다.
- VR에서 스틱으로 이동할 때 **편의용 비네트**(팩의 `misc/vignette`)가 시야 가장자리를 어둡게 합니다. 설정에서 끄는 토글은 아직 없습니다.
- Hierarchy의 오브젝트 이름은 스크립트가 이름으로 찾기 때문에 일부러 중국어로 두었습니다. [용어집](docs/glossary.md)을 참고하세요.

<a id="roadmap"></a>

## 🗺️ 로드맵

| 스프린트 | 기간(제안) | 중점 |
|---|---|---|
| 0 | 11/11 – 11/17 | 팀 온보딩: 번역, 문서, 한국어 검토 |
| 1 | 11/16 – 11/22 | 실제 VR: OpenXR, Meta Quest 프로필, 컨트롤러 테스트, 짧은 프로젝트 경로 |
| 2 | 11/23 – 11/29 | 설정의 언어 옵션, 영어·한국어 텍스트 맞춤 |
| 3 | 11/30 – 12/6 | 편의용 비네트, 테스트 수정, Quest 72fps |
| 4 | 12/7 – 12/13 | 플레이테스트, 최종 빌드, 데모 영상, 발표 자료 |

전체 백로그, 위험 요소, 팀원 검토 체크리스트: **[개발 계획](docs/ko/dev-plan.md)**.

## 📚 문서

| | English | 한국어 |
|---|---|---|
| 플레이 방법 | [how-to-play.md](docs/en/how-to-play.md) | [how-to-play.md](docs/ko/how-to-play.md) |
| 개발 계획 | [dev-plan.md](docs/en/dev-plan.md) | [dev-plan.md](docs/ko/dev-plan.md) |
| 현지화 | [localization.md](docs/en/localization.md) | [localization.md](docs/ko/localization.md) |
| 황당 별관(픽셀 텍스처, 퍼즐, 텔레메트리) | [absurd-annex.md](docs/en/absurd-annex.md) | [absurd-annex.md](docs/ko/absurd-annex.md) |
| 최종 라운드(에셋 규칙, UI 스타일, 사운드 대응표, 헤드셋 체크리스트) | [final-round.md](docs/en/final-round.md) | [final-round.md](docs/ko/final-round.md) |
| Twisted Space 설정(프로토타입) | [twisted-space-setup.md](docs/en/twisted-space-setup.md) | [twisted-space-setup.md](docs/ko/twisted-space-setup.md) |
| Twisted Space 데모 가이드(프로토타입) | [twisted-space-demo-guide.md](docs/en/twisted-space-demo-guide.md) | [twisted-space-demo-guide.md](docs/ko/twisted-space-demo-guide.md) |
| 용어집(中文 · EN · 한국어) | [glossary.md](docs/glossary.md) | |

## 🙏 크레딧

- **아트** — PNG 텍스처, 아이콘, 오프닝 키 아트는 이 프로젝트를 위해 절차적으로 제작했습니다([크레딧](Assets/TwistedSpace/Demo/Art/CREDITS.txt)).
- **황당 별관 아트** — 마인크래프트 블록 텍스처는 프로젝트의 `Texture/minecraft` 팩에서(`Assets/DepthLab/Minecraft`로 복사), 모빌슈트·탱크·병사·무기 모델은 프로젝트의 `Models` 폴더에서 가져왔습니다(`Tools/pdx_to_unity.py`로 `Assets/DepthLab/ReferenceModels`에 변환).
- **폰트** — Noto Sans CJK SC Medium, © Google / Adobe, [SIL Open Font License 1.1](Assets/TwistedSpace/Demo/Fonts/OFL.txt).
- **한국어 폰트** — Windows 시스템 폰트인 바탕(Batang). 실행 시 설치된 폰트에서 읽어 오며 이 저장소에는 포함되어 있지 않습니다.
- **오디오** — 프로젝트 안에서 절차적으로 생성(`Assets/DepthLab/Generated`).
- **Unity 패키지** — URP, XR Interaction Toolkit(XR Device Simulator 샘플 포함), Input System, TextMeshPro.
- **팀** — 역할과 회의록은 팀 Notion 워크스페이스에서 관리합니다.
