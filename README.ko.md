<p align="center">
  <img src="docs/images/hero.png" alt="TERMINAL WUT-01: 왜곡된 공간 탈출, 일부러 눈을 속이는 깊이 지각 VR 실험실. 옆에는 허브 파티, 오리 줄 세우기, 연못에서 터지는 탱크 화면이 걸려 있고, 바닥에는 크기가 다른 같은 상자 세 개와 멀리서 가까이 오는 오리 다섯 마리가 있습니다" width="100%">
</p>

<p align="center">
  <a href="README.md">English</a> · <b>한국어</b>
</p>

<p align="center">
  <a href="https://github.com/VikaKumaChR/escape-the-wuuuut/releases/latest"><img alt="최신 릴리스" src="https://img.shields.io/github/v/release/VikaKumaChR/escape-the-wuuuut?style=flat-square&label=release&color=FFB01A&labelColor=0b0f0a"></a>
  <img alt="Meta Quest 3 APK" src="https://img.shields.io/badge/Meta%20Quest%203-APK-7DFF6B?style=flat-square&labelColor=0b0f0a">
  <img alt="Unity 6000.6.8f1" src="https://img.shields.io/badge/Unity-6000.6.8f1-D1F5C7?style=flat-square&logo=unity&logoColor=white&labelColor=0b0f0a">
  <img alt="URP 17.6" src="https://img.shields.io/badge/URP-17.6-D1F5C7?style=flat-square&labelColor=0b0f0a">
  <img alt="XR Interaction Toolkit 3.3.2" src="https://img.shields.io/badge/XRI-3.3.2-D1F5C7?style=flat-square&labelColor=0b0f0a">
  <img alt="OpenXR 1.19" src="https://img.shields.io/badge/OpenXR-1.19-D1F5C7?style=flat-square&labelColor=0b0f0a">
  <img alt="UI 언어" src="https://img.shields.io/badge/UI-EN%20%7C%20%ED%95%9C%EA%B5%AD%EC%96%B4%20%7C%20%E4%B8%AD%E6%96%87-7DFF6B?style=flat-square&labelColor=0b0f0a">
  <img alt="오리: 5마리, 전부 거짓말쟁이" src="https://img.shields.io/badge/ducks-5%20%28all%20lying%29-FFD83A?style=flat-square&labelColor=0b0f0a">
  <img alt="상태: wuuuuuuuuut" src="https://img.shields.io/badge/status-wuuuuuuuuut~-E0301F?style=flat-square&labelColor=0b0f0a">
</p>

**왜곡된 공간 탈출(Escape the Distorted Space)**은 **VAMR(가상·증강·혼합 현실)** 수업을 위해 Unity 6에서 만든 VR 지각 실험실입니다.
반듯한 실험실 네 곳에서 뇌가 깊이를 어떻게 판단하는지 배웁니다. 그다음 문이 열리면 **황당 별관**이 나옵니다. 그곳에서는 상자를 먼 벽에 대고 들면 더 무거워지고, 낚싯대로 AK-47을 낚고, 연못에 탱크가 잠겨 있고, 오리 다섯 마리가 자기 크기를 속입니다.

*wuuuuuuuuut~*

> [!TIP]
> **Quest 3가 있나요?** [최신 릴리스](https://github.com/VikaKumaChR/escape-the-wuuuut/releases/latest)에서 `DepthLab-Quest.apk`를 받아 사이드로드하세요. adb는 없어도 됩니다([방법](#-빠른-시작)).
> **헤드셋이 없나요?** 게임 전체를 Unity 에디터에서 키보드와 마우스로도 플레이할 수 있습니다.

## ✨ 주요 특징

<table>
  <tr>
    <td width="64"><img src="docs/images/icons/observe.png" width="48" alt=""></td>
    <td><b>직접 해 보며 배우기.</b> 양안 시차, 운동 시차, 폰조·뮐러-라이어 착시, 반사를 각각 손과 시점으로 푸는 퍼즐로 만들었습니다.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/duck.png" width="48" alt=""></td>
    <td><b>황당 별관.</b> 강제 원근법(잡은 물체가 시각(視角)을 유지하므로 먼 벽에 대면 커지고 질량도 늘어남), 던지고 감는 낚시, 등을 돌린 사이 바뀌는 방, 크기 항등성을 재는 오리 줄 세우기. 방문할 때마다 분석용 CSV 행동 로그를 남깁니다.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/headset.png" width="48" alt=""></td>
    <td><b>데스크톱과 Meta Quest 3.</b> 같은 씬, 같은 코드: 에디터에서는 마우스와 키보드, 헤드셋에서는 OpenXR. 머리를 따라오지 않는 월드 스페이스 UI, 스냅 회전, 머리 추적을 유지하는 일시정지.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/rod.png" width="48" alt=""></td>
    <td><b>감정이 있는 낚싯대.</b> 트리거를 누르고 있으면 충전되고, 똑딱 소리와 점점 강해지는 진동이 얼마나 멀리 날아갈지 알려 줍니다. 휘두르면 힘이 더해지고, 손목을 비틀면 감깁니다.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/nova.png" width="48" alt=""></td>
    <td><b>로봇 가이드 노바.</b> 실험실에서 진행 상황과 실수에 반응하고, 요청하면 목표를 다시 알려 주며 힌트도 줍니다(힌트는 감점). 별관에서는 고정된 벽 터미널이 안내하고, 따라다니는 것은 없습니다(경비병만 빼고).</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/complete.png" width="48" alt=""></td>
    <td><b>점수와 진행.</b> 시간, 실수, 힌트, 재시도로 실험실마다 별 최대 3개. 실험실은 순서대로 열리고 최고 기록이 저장됩니다. 별관을 클리어하면 허브에서 파티가 열립니다.</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/lang.png" width="48" alt=""></td>
    <td><b>3개 언어.</b> 검토하기 쉬운 <a href="Assets/Localization/Data/strings.csv">문자열 표</a> 하나로 English, 한국어, 中文 지원. <kbd>L</kbd> 키나 메인 메뉴의 <b>LANGUAGE</b> 버튼으로 바꿉니다(VR에서도 됩니다).</td>
  </tr>
  <tr>
    <td><img src="docs/images/icons/reset.png" width="48" alt=""></td>
    <td><b>반복 개발에 적합.</b> 에디터 씬 빌더, 테스트 파일 19개, 게임을 직접 플레이하며 74개 항목을 스크린샷과 함께 확인하는 데스크톱 검토 스크립트, Z-파이팅 보고 도구.</td>
  </tr>
</table>

## 🧪 네 개의 실험실(+ 말이 안 되는 하나)

<p align="center"><img src="docs/images/chapters.png" alt="01 시차의 방, 02 패럴랙스 숲, 03 착시의 회랑, 04 빛의 미로, 그리고 낚싯대에 오리가 걸린 황당 별관" width="100%"></p>

| # | 실험실 | 배우는 것 | 하는 일 |
|---|---|---|---|
| 01 | **시차의 방** | 양안 시차 | 서로 다른 세 깊이에 있는 와이어프레임 목표에 컬러 도형 세 개를 넣습니다. |
| 02 | **패럴랙스 숲** | 운동 시차 | 왼쪽, 오른쪽 순서로 관찰하면 가까운 나뭇잎이 먼 나뭇잎보다 많이 움직이며 숨은 발판 길이 드러납니다. |
| 03 | **착시의 회랑** | 폰조·뮐러-라이어 착시 | 두 정육면체와 두 선분이 정말 다른지 판단한 뒤, 배경이 왜 눈을 속였는지 확인합니다. |
| 04 | **빛의 미로** | 반사와 재질 | 광원을 맞추고 거울을 돌려 반사광이 수신기에 고정되게 합니다. |
| ?? | **황당 별관** | 강제 원근법, 원격 조작, 크기 항등성, 변화맹, 공간 갱신 | 10 kg 상자를 키워 저울을 60 kg에 맞추고, 선반 위 열쇠를 낚아 소켓에 맞게 크기를 바꾸고, *진짜로* 가장 큰 오리를 고르고, 방이 뒤에서 바뀌는 동안 U자 복도를 걷고, 처음 들어온 곳을 가리킨 다음, 벽을 날려 밖으로 나갑니다. |

전체 조작법과 공략(스포일러): **[플레이 방법](docs/ko/how-to-play.md)**. 별관 자세히 보기: **[황당 별관](docs/ko/absurd-annex.md)**.

## 🦆 황당 별관 안에서

<table>
  <tr>
    <td width="50%"><img src="docs/images/final-round/41-duck-reveal.png" alt="난간 뒤에 작은 것부터 큰 것 순서로 줄 선 오리 다섯 마리"></td>
    <td width="50%"><img src="docs/images/final-round/32-ak-fished-and-fired.png" alt="공중에서 낚은 AK-47로 연못 속 탱크를 쏘는 장면"></td>
  </tr>
  <tr>
    <td align="center">오리 다섯 마리, 시각은 하나. 먼저 답하면 그다음에 줄을 서서 자백합니다.</td>
    <td align="center">떠 있는 AK-47에 낚싯줄을 던져 감으면 바로 손에 들립니다.</td>
  </tr>
  <tr>
    <td><img src="docs/images/final-round/10-hall-explosion.png" alt="낚시 홀 연못에서 탱크가 폭발하는 장면"></td>
    <td><img src="docs/images/final-round/25-guard-following.png" alt="플레이어 옆에 서 있는 로비 경비병"></td>
  </tr>
  <tr>
    <td align="center">연못 속 탱크. 무언가 터집니다. 카메라는 절대 흔들리지 않습니다(편의 규칙).</td>
    <td align="center">경비병은 어디든 따라옵니다. 밀지는 않습니다. 가이드가 아니라 표적입니다.</td>
  </tr>
  <tr>
    <td><img src="docs/images/final-round/30-tank-turret-view.png" alt="탱크 위에서 내려다본 낚시 홀의 로봇 조각상 두 개"></td>
    <td><img src="docs/images/final-round/36-hub-party.png" alt="허브 무대에서 춤추는 병사들"></td>
  </tr>
  <tr>
    <td align="center">탱크 포신을 타고 올라갈 수 있습니다. 열쇠는 포탑 위에서 낚습니다.</td>
    <td align="center">허브로 돌아오면 모두가 춤춥니다. 로봇도요. 특히 로봇이요.</td>
  </tr>
</table>

## 📸 메뉴

<table>
  <tr>
    <td width="50%"><img src="docs/images/final-round/43-menu-language-button.png" alt="챕터 카드 아래에 LANGUAGE 버튼이 있는 영어 메인 메뉴"></td>
    <td width="50%"><img src="docs/images/final-round/42-hub-chinese-unifont.png" alt="GNU Unifont로 표시된 중국어 허브 메뉴"></td>
  </tr>
  <tr>
    <td align="center">메인 메뉴 · English · 챕터 카드 아래 <b>LANGUAGE</b></td>
    <td align="center">허브 메뉴 · 中文(GNU Unifont)</td>
  </tr>
</table>

기능별 스크린샷 더 보기: [최종 라운드 › 검토 스크린샷](docs/ko/final-round.md#-검토-스크린샷-데스크톱-에디터).

## 🚀 빠른 시작

### 🥽 Meta Quest 3에서

1. [최신 릴리스](https://github.com/VikaKumaChR/escape-the-wuuuut/releases/latest)에서 **`DepthLab-Quest.apk`**(약 77 MB)를 받습니다. PC에서 받아도, 헤드셋 브라우저에서 받아도 됩니다.
2. 설치합니다. 헤드셋의 개발자 모드가 켜져 있어야 합니다.
   - **adb가 있으면:** `adb install -r DepthLab-Quest.apk`
   - **adb 없이:** APK를 헤드셋의 **Download** 폴더에 넣습니다(브라우저로 받으면 그곳에 저장되고, PC에서는 케이블을 연결해 파일 접근을 허용합니다). 그다음 헤드셋에서 AnExplorer 같은 파일 관리자로 Download를 열고 APK를 눌러 **설치**(또는 **업데이트**)를 고릅니다.
3. **라이브러리 › 알 수 없는 출처**에서 실행합니다. 이름은 **My project**입니다. 네, 정말로요.

### 🖥️ Unity 에디터에서(키보드 + 마우스)

1. Unity Hub로 **Unity 6000.6.8f1**을 설치합니다(다른 버전은 프로젝트 업그레이드를 요구합니다).
2. 저장소를 클론합니다. **Windows에서는 `C:\dev\`처럼 짧은 경로에 클론하세요.** 프로젝트가 깊은 폴더 안에 있으면 Unity 패키지 경로가 260자 제한을 넘습니다.
   ```bash
   git clone https://github.com/VikaKumaChR/escape-the-wuuuut.git
   ```
3. Unity Hub › **Add › Add project from disk**로 폴더를 엽니다. 첫 임포트에는 몇 분이 걸립니다.
4. Unity가 **`Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity`**를 자동으로 엽니다(빈 *Untitled* 씬이 보이면 Project 창에서 이 씬을 더블클릭하세요). **▶ Play**를 누른 뒤 **Game** 뷰 안을 클릭합니다.
5. <kbd>L</kbd> 키나 메인 메뉴의 **LANGUAGE**를 누르면 **English → 한국어 → 中文** 순으로 바뀝니다.

APK를 직접 빌드하려면: [최종 라운드 › Meta Quest 3 빌드와 설치](docs/ko/final-round.md#-meta-quest-3-빌드와-설치).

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
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "monospace", "primaryColor": "#10170e", "primaryTextColor": "#d1f5c7", "primaryBorderColor": "#ffb01a", "lineColor": "#4caf50", "secondaryColor": "#10170e", "tertiaryColor": "#0b0f0a", "textColor": "#4caf50", "edgeLabelBackground": "#0b0f0a"}}}%%
flowchart LR
    MENU([메인 메뉴]) --> TUT[튜토리얼<br/>7단계 연습]
    TUT --> MENU
    MENU --> L1[01 시차의 방<br/>양안 시차]
    L1 --> L2[02 패럴랙스 숲<br/>운동 시차]
    L2 --> L3[03 착시의 회랑<br/>폰조 · 뮐러-라이어]
    L3 --> L4[04 빛의 미로<br/>반사 · 재질]
    L4 --> FIN([최종 요약<br/>별 · 최고 기록])
    L4 -. 포털이 열림 .-> ANNEX{{"황당 별관<br/>상자 · 낚싯대 · 소켓 · 오리<br/>바뀌는 방 · 피날레"}}
    ANNEX --> PARTY([허브 파티<br/>모두 춤춤])
    L1 & L2 & L3 & L4 -. Esc .-> PAUSE[일시정지 · 설정]
    classDef wut fill:#2a0f0b,stroke:#e0301f,color:#ffd8c8
    class ANNEX,PARTY wut
```

## 🏗️ 구조

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "monospace", "primaryColor": "#10170e", "primaryTextColor": "#d1f5c7", "primaryBorderColor": "#ffb01a", "lineColor": "#4caf50", "secondaryColor": "#10170e", "tertiaryColor": "#0b0f0a", "clusterBkg": "#0b0f0a", "clusterBorder": "#7dff6b", "titleColor": "#ffb01a"}}}%%
flowchart TB
    subgraph RT["런타임 어셈블리"]
        LOC["DistortedSpace.Localization<br/>Loc API · 문자열 표 · 대체 폰트"]
        TS["TwistedSpace.Runtime<br/>강제 원근 퍼즐 · XR 월드 스페이스 패널"]
        DL["DepthLab.Runtime<br/>앱 흐름 · 4개 실험실 · 황당 별관 · HUD · 노바"]
    end
    subgraph ED["에디터 어셈블리"]
        DLE["DepthLab.Editor<br/>씬 빌더 · Quest 빌드 수정 · 검토"]
        DLQ["DepthLab.Quest.Editor<br/>OpenXR 설정 · APK 빌드"]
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
├─ DepthLab/          현재 게임: 앱 흐름, 4개 실험실, HUD, 노바 가이드, 설정
│  ├─ Runtime/        게임 플레이 스크립트          (DepthLab.Runtime)
│  │  └─ Absurd/      별관: 상자, 낚싯대, 오리, 경비병, 바뀌는 방, 피날레, 텔레메트리
│  ├─ Editor/         씬 빌더, Quest 빌드 수정, 데스크톱 검토
│  │  └─ Quest/       OpenXR 패키지, 설정, APK 빌드
│  ├─ Minecraft/      주어진 팩에서 복사한 블록 텍스처, UI 시트, 폰트
│  ├─ Audio/          주어진 팩에서 변환한 사운드
│  ├─ Generated/      생성한 메시, 머티리얼, 오디오, 폰트 아틀라스
│  ├─ Nova/, UI/      프리팹
│  └─ Tests/          에디트 모드 테스트
├─ TwistedSpace/      초기 프로토타입: 강제 원근 퍼즐, XR 패널, 시뮬레이터 리그
├─ Localization/      영어·한국어·중국어 문자열 표, 런타임, GNU Unifont
├─ Samples/           XR Device Simulator 샘플(XRI 3.3.2)
└─ Scenes/            수정하지 않은 SampleScene
Tools/                Python 도우미: 모델 변환, 에셋 가져오기, README 그림
docs/                 2개 언어 문서(en/, ko/), 용어집, 이미지
```
</details>

## 🌐 언어

메뉴, HUD, 튜토리얼, 챕터 목표, 힌트, 노바의 대사, 별관 터미널까지 플레이어에게 보이는 모든 문자열을 **영어, 한국어, 중국어**로 제공합니다.
중국어가 원문(키)으로 유지되므로 씬은 하나도 바꿀 필요가 없었습니다. 중국어는 프로젝트에 포함된 16픽셀 픽셀 폰트 **GNU Unifont**로 표시됩니다. 한국어는 **바탕(Batang)** 체로 표시됩니다. 실행 시 Windows에 설치된 폰트에서 읽어 오며(이 저장소에는 없음), 바탕체가 없으면 프로젝트에 포함된 Noto Sans CJK로 표시됩니다.
동작 방식과 번역 수정 방법: **[현지화 가이드](docs/ko/localization.md)**.

## ⚠️ 알려진 문제

- **Quest 3, 아직 확인할 것** — 헤드 트래킹, 레이, 메뉴는 2026-12-10에 Quest 3에서 확인했습니다. v1.1의 변경(4차, VR에서의 실험실 02 보기 버튼 포함)은 아직 헤드셋에서 해 보지 않았습니다. 전체 테스트 체크리스트도 아직이고, 72 fps도 측정하지 않았습니다.
- **헤드셋 라이브러리에서 앱 이름이 "My project"입니다.** 이름을 바꾸면 데스크톱 저장 데이터 위치가 바뀌므로 지금은 그대로 둡니다.
- **Windows 경로 길이** — 프로젝트 폴더가 너무 깊으면 일부 에디터 창(Input Actions 편집기, Render Pipeline Converter)이 오류를 냅니다. 짧은 경로를 사용하세요.
- **기존 테스트 실패** — EditMode 239개 중 216개 통과(2026-12-10). 실패한 23개는 Quest 작업 전과 같은 테스트이며, 처음 가져온 원본에서도 이미 실패했습니다. [개발 계획](docs/ko/dev-plan.md)의 T12, T19를 참고하세요. PlayMode는 중간 과제 때 마지막으로 실행했습니다(61개 중 19개 통과).
- **Unity Cloud 연결** — 프로젝트가 아직 원작자의 Unity Cloud 프로젝트에 연결되어 있어 시작할 때 무해한 403 오류가 기록됩니다.
- VR에서 스틱으로 이동할 때 **편의용 비네트**(팩의 `misc/vignette`)가 시야 가장자리를 어둡게 합니다. 설정에서 끄는 토글은 아직 없습니다.
- Hierarchy의 오브젝트 이름은 스크립트가 이름으로 찾기 때문에 일부러 중국어로 두었습니다. [용어집](docs/glossary.md)을 참고하세요.

<a id="roadmap"></a>

## 🗺️ 여기까지 온 길

| 날짜 | 일어난 일 |
|---|---|
| 2026-11-11 | 중간 과제 프로토타입: 실험실 네 곳, 노바, 중국어 원문 옆에 영어와 한국어 |
| 2026-12-01 | 황당 별관: 강제 원근법, 낚시, 불가능한 방, HCI 텔레메트리, 주어진 팩의 픽셀 텍스처 |
| 2026-12-08 | 별관을 메인 씬으로 옮김, Z-파이팅 잡기 |
| 2026-12-10 | 최종 라운드: 원샷 환경음, 허브 파티, 경비병, 오리, GNU Unifont. 첫 Quest 3 빌드, 첫 어지러운 테스트. 그리고 수정과 **[v1.0.0](https://github.com/VikaKumaChR/escape-the-wuuuut/releases/tag/v1.0.0)** |
| 2026-12-11 | 4차: 작고 조용한 안내판, 벽의 화살표, 손에 닿으면 터지는 탱크(위의 폭탄 제거), 피날레 진행 막힘 두 가지 수정, 총마다 다른 소리와 쏠 수 있는 총 두 자루 추가, 허브 위를 나는 Tu-22와 T자 자세의 윙맨, 투르크멘 병사, 실험실 02에서 새처럼 나는 병사들, VR에서도 동작하는 실험실 02 보기 버튼: **[v1.1](https://github.com/VikaKumaChR/escape-the-wuuuut/releases/tag/v1.1)** |

처음 세운 스프린트 계획, 백로그, 위험 요소, 팀원 검토 체크리스트: **[개발 계획](docs/ko/dev-plan.md)**.

## 📚 문서

| | English | 한국어 |
|---|---|---|
| 플레이 방법 | [how-to-play.md](docs/en/how-to-play.md) | [how-to-play.md](docs/ko/how-to-play.md) |
| 개발 계획 | [dev-plan.md](docs/en/dev-plan.md) | [dev-plan.md](docs/ko/dev-plan.md) |
| 현지화 | [localization.md](docs/en/localization.md) | [localization.md](docs/ko/localization.md) |
| 황당 별관(픽셀 텍스처, 퍼즐, 텔레메트리) | [absurd-annex.md](docs/en/absurd-annex.md) | [absurd-annex.md](docs/ko/absurd-annex.md) |
| 최종 라운드(에셋 규칙, UI 스타일, 사운드 대응표, Quest 빌드, 헤드셋 체크리스트) | [final-round.md](docs/en/final-round.md) | [final-round.md](docs/ko/final-round.md) |
| Twisted Space 설정(프로토타입) | [twisted-space-setup.md](docs/en/twisted-space-setup.md) | [twisted-space-setup.md](docs/ko/twisted-space-setup.md) |
| Twisted Space 데모 가이드(프로토타입) | [twisted-space-demo-guide.md](docs/en/twisted-space-demo-guide.md) | [twisted-space-demo-guide.md](docs/ko/twisted-space-demo-guide.md) |
| 용어집(中文 · EN · 한국어) | [glossary.md](docs/glossary.md) | |

## 🙏 크레딧

- **텍스처, UI, 픽셀 폰트** — 블록 텍스처, 콘솔 시트 `widgets.png`, 비트맵 폰트 `ascii.png`는 프로젝트에 주어진 `Texture/minecraft` 팩에서 가져왔습니다(`Assets/DepthLab/Minecraft`로 복사). AI로 생성하거나 업스케일한 이미지는 어디에도 없습니다. [최종 라운드](docs/ko/final-round.md)의 규칙을 참고하세요.
- **모델** — 모빌슈트, 탱크, 병사, 무기, 빅벤은 프로젝트에 주어진 `Models` 폴더에서 가져왔습니다(`Tools/pdx_to_unity.py`로 `Assets/DepthLab/ReferenceModels`에 변환).
- **오디오** — 주어진 `Sounds` 팩과 팩 자체의 사운드이며, Unity에 필요한 경우 변환했습니다(모든 파일은 [asset-sources.csv](docs/asset-sources.csv)에 기록). 일부 효과음과 테마는 절차적으로 생성했습니다(`Assets/DepthLab/Generated`).
- **README 그림** — 위 파일들과 에디터에서 찍은 스크린샷을 [`Tools/make_readme_art.py`](Tools/make_readme_art.py)로 합성했습니다. 오리는 한 픽셀씩 직접 찍었습니다.
- **프로토타입 아트** — Twisted Space 프로토타입의 원래 PNG 텍스처와 아이콘([크레딧](Assets/TwistedSpace/Demo/Art/CREDITS.txt)).
- **폰트** — Noto Sans CJK SC Medium, © Google / Adobe, [SIL Open Font License 1.1](Assets/TwistedSpace/Demo/Fonts/OFL.txt). 중국어용 GNU Unifont 18.0.02([라이선스 안내](Assets/Localization/Fonts/Unifont-LICENSE.txt)). 한국어용 바탕(Batang)은 실행 시 읽어 오는 Windows 시스템 폰트이며 이 저장소에는 포함되어 있지 않습니다.
- **Unity 패키지** — URP, XR Interaction Toolkit(XR Device Simulator 샘플 포함), Input System, TextMeshPro, OpenXR.
- **팀** — 역할과 회의록은 팀 Notion 워크스페이스에서 관리합니다.

<p align="center"><sub>오리는 다치지 않았습니다. 몇 마리는 낚였습니다.</sub></p>
