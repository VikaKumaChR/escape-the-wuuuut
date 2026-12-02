# 组内简报 · 팀 브리핑 — 荒诞附馆 + 像素纹理 + 参考模型 · 황당 별관 + 픽셀 텍스처 + 참조 모델

> 每节先中文、后韩文。幻灯片版：[team-briefing.pptx](team-briefing.pptx)
> 각 섹션은 중국어 다음에 한국어로 적었습니다. 슬라이드판: [team-briefing.pptx](team-briefing.pptx)

---

## 1. 一句话总结 · 한 줄 요약

**中文：** Lab 04 之后新增了一个「荒诞附馆」：Superliminal 式强迫透视、How to Fish 式抛竿收线、背后偷换的不可能房间，并配有 CSV 行为记录，可直接用于 2D 桌面 vs Quest VR 的对照实验。全场景改用我们自己的 Minecraft 贴图，附馆里摆放了 `Models` 文件夹中的模型。

**한국어:** Lab 04 다음에 「황당 별관」을 추가했습니다. Superliminal 식 강제 원근, How to Fish 식 낚싯대 던지기·감기, 등 뒤에서 바뀌는 불가능한 방이 있고, CSV 행동 기록이 있어 2D 데스크톱 vs Quest VR 비교 실험에 바로 쓸 수 있습니다. 전체 씬은 우리 Minecraft 텍스처를 쓰고, 별관에는 `Models` 폴더의 모델을 배치했습니다.

---

## 2. 怎么跑起来 · 실행 방법

**中文：**
1. 拉取最新 `main`（`git pull`）。
2. 用 Unity 6000.6 打开项目，打开 `Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity`。
3. 菜单 **DEPTHLAB ▸ Absurd Annex ▸ Build Or Rebuild**（会自动生成模型、贴图和附馆）。
4. 菜单 **DEPTHLAB ▸ Localization ▸ Apply Chinese In Place**，然后保存场景。
5. Play → 大厅菜单左侧的「荒诞附馆」控制台 → 进入。没通关 Lab 04 的话先把「试点解锁」打开。

**한국어:**
1. 최신 `main`을 받습니다(`git pull`).
2. Unity 6000.6으로 프로젝트를 열고 `Assets/TwistedSpace/Demo/Scenes/ParallaxChamber.unity`를 엽니다.
3. 메뉴 **DEPTHLAB ▸ Absurd Annex ▸ Build Or Rebuild**(모델, 텍스처, 별관이 자동 생성됩니다).
4. 메뉴 **DEPTHLAB ▸ Localization ▸ Apply Chinese In Place** 후 씬을 저장합니다.
5. Play → 로비 메뉴 왼쪽의 「황당 별관」 콘솔 → 입장. Lab 04를 안 깼다면 먼저 「파일럿 잠금 해제」를 켜세요.

---

## 3. 附馆流程与测量 · 별관 진행과 측정

| 关卡 · 단계 | 玩法 · 할 일 | HCI 指标 · HCI 지표 |
|---|---|---|
| 压力板 · 압력판 | 用强迫透视把 10 kg 木箱放大到 60 kg · 강제 원근으로 10kg 상자를 60kg까지 키우기 | 强迫透视放置（距离、缩放、质量）· 강제 원근 배치(거리, 배율, 질량) |
| 钓鱼 · 낚시 | 抛竿钓高台上的钥匙（靴子是诱饵）· 높은 단의 열쇠 낚기(장화는 미끼) | 非同构远程操控 · 비등형 원격 조작 |
| 插槽 · 슬롯 | 把钥匙调到 60 cm ±20% · 열쇠를 60cm ±20%로 맞추기 | 尺寸校准 · 크기 보정 |
| 鸭子 · 오리 | 选出真正最大的鸭子（五只视角相同）· 실제로 가장 큰 오리 고르기(시각 동일) | 大小恒常性 · 크기 항등성 |
| 走廊 · 복도 | U 型走廊，背后偷换房间 · U자 복도, 등 뒤에서 방 교체 | 变化盲 / 不可能空间 · 변화맹 / 불가능한 공간 |
| 指向 · 가리키기 | 指向最初入口 · 처음 입구 가리키기 | 空间更新误差 · 공간 갱신 오차 |
| 提问 · 질문 | 这里和鸭子房间是同一位置吗？· 여기가 오리 방과 같은 위치인가? | 重叠空间觉察 · 중첩 공간 인식 |

---

## 4. 操作 · 조작

| 动作 · 동작 | 桌面 · 데스크톱 | Quest |
|---|---|---|
| 抓取并缩放 · 잡고 크기 바꾸기 | 按住左键 · 왼쪽 버튼 누른 채 | 扳机 · 트리거 |
| 抛竿 · 던지기 | 按住左键蓄力，松开 · 왼쪽 버튼으로 힘 모으고 놓기 | 按住扳机挥动，松开 · 트리거 누른 채 휘두르고 놓기 |
| 收线 · 감기 | 滚轮或空格 · 휠 또는 스페이스 | 转动手腕或 A/X · 손목 돌리기 또는 A/X |
| 放下 / 收竿 · 놓기 / 넣기 | F | B/Y |
| 语言切换 · 언어 전환 | L | — |

---

## 5. 美术：Minecraft 贴图 + 参考模型 · 아트: Minecraft 텍스처 + 참조 모델

**中文：**
- 贴图来自 `Texture/minecraft`，复制到 `Assets/DepthLab/Minecraft`（石头、橡木板、砖、石砖地板、铁块、水、金块、白羊毛），Point 过滤、无压缩、保留 Mipmap。
- 鸭子、镜子、Lab 04 材质样本和 Nova 不贴图（它们本身是实验刺激）。
- 模型来自 `Models`，用 `Tools/pdx_to_unity.py` 转换到 `Assets/DepthLab/ReferenceModels`。

**한국어:**
- 텍스처는 `Texture/minecraft`에서 `Assets/DepthLab/Minecraft`로 복사했습니다(돌, 참나무 판자, 벽돌, 석재 벽돌 바닥, 철 블록, 물, 금 블록, 흰 양털). Point 필터, 압축 없음, 밉맵 유지.
- 오리, 거울, Lab 04 재질 샘플, 노바에는 텍스처를 입히지 않습니다(실험 자극이기 때문).
- 모델은 `Models`에서 `Tools/pdx_to_unity.py`로 `Assets/DepthLab/ReferenceModels`에 변환했습니다.

| 位置 · 위치 | 模型 · 모델 |
|---|---|
| 附馆大厅 · 별관 로비 | 1.8 m 民兵守卫 · 1.8m 민병 경비원 |
| 钓鱼厅西侧 · 낚시 홀 서쪽 | 5 m RX-78-2 雕像、Challenger 2 坦克 · 5m RX-78-2 동상, Challenger 2 탱크 |
| 钓鱼厅东侧 · 낚시 홀 동쪽 | NT-1（盾、加特林）、GM Cannon、光束步枪 · NT-1(방패, 개틀링), 짐 캐논, 빔 라이플 |
| 钓竿 / 竿架 · 낚싯대 / 거치대 | 光剑柄作握把、AK-12 · 빔 사벨 손잡이, AK-12 |
| 大厅入口 · 홀 입구 | 可抓取的 60 cm RX-78 手办（能放大到约 4.8 m）· 잡을 수 있는 60cm RX-78 피규어(약 4.8m까지 확대) |

---

## 6. 实验设计 · 실험 설계

**中文：**
- **自变量：** 模态（`desktop_2d` / `vr_6dof`，自动识别）、纹理（pixel / flat）、Nova 语气（荒诞 / 中性）。
- 条件在大厅控制台设定；桌面版也可用启动参数：`-participant 7 -texture off -tone neutral -absurd-unlock`。
- **数据：** 每次进入写一个 CSV；姿态每 100 ms 一行，事件各一行（抓取、抛竿、钓到、插槽、鸭子、换房、指向、提问……）。
- 路径：Windows `%USERPROFILE%\AppData\LocalLow\<公司>\<产品>\DepthLabTelemetry\`；Quest 用 `adb pull` 从 `/sdcard/Android/data/<包名>/files/DepthLabTelemetry/` 取。
- 字段说明见 [docs/ko/absurd-annex.md](ko/absurd-annex.md)（韩文）/ [docs/en/absurd-annex.md](en/absurd-annex.md)（英文）。

**한국어:**
- **독립 변수:** 모달리티(`desktop_2d` / `vr_6dof`, 자동 판별), 텍스처(pixel / flat), 노바 어조(황당 / 중립).
- 조건은 로비 콘솔에서 설정하며, 데스크톱 빌드는 실행 옵션도 됩니다: `-participant 7 -texture off -tone neutral -absurd-unlock`.
- **데이터:** 입장할 때마다 CSV 하나. 자세는 100ms마다 한 줄, 이벤트는 각각 한 줄(잡기, 던지기, 획득, 슬롯, 오리, 방 교체, 가리키기, 질문 등).
- 위치: Windows `%USERPROFILE%\AppData\LocalLow\<회사>\<제품>\DepthLabTelemetry\`, Quest는 `/sdcard/Android/data/<패키지>/files/DepthLabTelemetry/`에서 `adb pull`.
- 열 설명은 [docs/ko/absurd-annex.md](ko/absurd-annex.md)를 보세요.

---

## 7. 已知问题 · 알려진 문제

**中文：**
- ⚠️ Minecraft 贴图比纯色暗，**pixel 与 flat 条件亮度不一致**。报告中要把亮度当作混杂变量或局限性写明。
- 控制台可能还会打印旧的「LocalOnly / git-ignored」提示，忽略即可，**不要删除** `Assets/DepthLab/Minecraft`。
- 第一次 Build 后 git 可能显示 8 张 Minecraft PNG 被修改（Unity 重新编码，像素不变），直接提交即可。
- 编辑器里 **Revert To Flat** 之后模型会变成无贴图，重新 **Build Or Rebuild** 即可恢复（运行时不受影响）。
- 尚未在 Quest 真机上测试 72 fps。模型共约 7.9 万三角形、12 个 draw call；卡顿时先关掉 `Militia Guard` 或 `Challenger 2 Tank`。

**한국어:**
- ⚠️ Minecraft 텍스처가 단색보다 어두워 **pixel과 flat 조건의 밝기가 다릅니다**. 보고서에 밝기를 혼입 변수 또는 한계로 적어야 합니다.
- 콘솔에 예전 「LocalOnly / git-ignored」 메시지가 나올 수 있습니다. 무시하고 `Assets/DepthLab/Minecraft`는 **지우지 마세요**.
- 첫 Build 후 git에 Minecraft PNG 8개가 수정됨으로 보일 수 있습니다(Unity가 다시 인코딩, 픽셀은 동일). 그대로 커밋하면 됩니다.
- 에디터에서 **Revert To Flat** 후에는 모델 텍스처가 사라집니다. **Build Or Rebuild**로 복구됩니다(실행 중에는 영향 없음).
- Quest 실기기 72fps는 아직 테스트하지 않았습니다. 모델은 삼각형 약 7.9만 개, 드로우 콜 12개이며, 프레임이 떨어지면 `Militia Guard`나 `Challenger 2 Tank`부터 끄세요.

---

## 8. 下一步分工建议 · 다음 할 일(제안)

| 任务 · 작업 | 说明 · 설명 |
|---|---|
| Quest 打包测试 · Quest 빌드 테스트 | 接 OpenXR，真机测帧率与晕动 · OpenXR 연결, 실기기 프레임과 멀미 확인 |
| 试点实验 · 파일럿 실험 | 2–3 人各跑桌面与 VR，检查 CSV · 2–3명이 데스크톱과 VR을 각각 진행, CSV 확인 |
| 数据分析脚本 · 분석 스크립트 | 按 `event` 汇总反应时与误差 · `event`별 반응 시간과 오차 집계 |
| 报告 / 简报 · 보고서 / 발표 | 用第 3、6 节的指标表 · 3, 6절의 지표 표 활용 |
| 亮度混杂处理 · 밝기 혼입 처리 | 决定是写成局限还是改回亮度匹配 · 한계로 둘지 밝기 맞춤으로 되돌릴지 결정 |
