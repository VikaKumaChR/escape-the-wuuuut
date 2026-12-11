using System.Collections.Generic;

namespace DepthLab.Absurd
{
    public enum AbsurdStage { Plate, Fish, Socket, Ducks, Walk, Point, Probe, Finale, Escape, Done }

    /// <summary>
    /// Nova's two scripts, indexed by AbsurdCue. Both tones carry the same instructions (controls, goals, feedback),
    /// so the tone condition changes only the framing; neither tone ever mentions the room swap.
    /// Keys are Simplified Chinese and translated in Assets/Localization/Data/strings.csv.
    /// </summary>
    public static class AbsurdLines
    {
        private static readonly string[] Absurd =
        {
            "欢迎来到荒诞附馆，我是本馆认证讲师诺娃。第一课：看起来多大，它就有多大。按住扳机或鼠标左键抓起木箱，看向远处再松手，用它把压力板压到 60 公斤。",
            "很好。木箱会飞到你看着的地方，越远越大，因为它很爱面子。松手后，体重按新身材计算。",
            "压力板表示：重量不够，诚意也不够。抓起木箱，看向更远处再松手，让它长大一点。",
            "压力板已被说服，大门开启。请勿感谢木箱，它会骄傲。",
            "这里是钓鱼厅。钥匙在高台上，本馆不提供梯子，只提供钓竿。钓竿在入口右侧的架子上，点一下就能拿。",
            "钓竿已装备。标准姿势：用射线对准目标，按住扳机，像赶苍蝇一样挥出去再松开，挥得越快飞得越远。收线请转动手腕，方向随意，或按住 A/X。B/Y 是后悔键。",
            "钓竿已装备。按住左键蓄力，蓄得越久甩得越远，对准目标松开。收线请滚动滚轮或按住空格。F 是后悔键。",
            "上钩了！注意：你收的是线，缩的是它。离你越近，它越小，这叫礼貌。",
            "恭喜钓到一只靴子。按照钓鱼传统，靴子必须立刻放生。钥匙在高台上。",
            "钥匙已入手，并且因为害羞缩小了。把它带到西墙门边的插槽，插槽只收 60 厘米的钥匙。",
            "插槽表示：这不是钥匙。插槽很有原则，只收钥匙。",
            "太小了，插槽觉得被冒犯。抓住钥匙，看向更远处让它长大，再放进去。",
            "太大了，插槽吓坏了。抓住钥匙，看向更近处让它冷静缩小，再放进去。",
            "完美尺寸，插槽很满意。西侧走廊已开放，请前往鸭子鉴定室。",
            "这里是鸭子鉴定室。五只鸭子在你眼里一样大，但真实尺寸各不相同。请站在门口，点击真实尺寸最大的那只。鉴定口诀：鸭子不会说谎，距离会。",
            "这只鸭子只是离你比较近，并不比较大。鸭子协会提醒：近大远小是视觉，不是鸭格。请再试一次。",
            "鉴定正确！最远的鸭子其实最大。看它们排好队：在门口看一样大，站在一起才发现最大的那只将近最小的三倍。大小不是看出来的，是大脑用地板纹理、透视和远近算出来的。现在鸭子随便点，它们很乐意。然后沿走廊继续前进，行走时请目视前方，这是走廊礼仪。",
            "到达随堂测验室。请保持镇定，测验马上开始。",
            "随堂测验！请凭感觉指向你最初进入本馆的位置，按扳机或左键确认。指错不扣分，只扣面子。",
            "最后一题，请诚实作答。诺娃保证不告诉任何人，除了数据表。",
            "全部完成！你已获得荒诞附馆结业证书（隐形）。6 秒后返回大厅。",
            "有东西掉出了世界。别担心，本馆支持退货，它已经回到原位。",
            "走廊专用规则：请目视前方行走，本馆不对撞墙负责。",
            "最后一关！测验室的出口被一辆坦克堵死了，它是倒着开进墙里的。地上的水坑里泡着一辆小坦克，引信非常敏感：一碰到你的手就会爆。用钓竿把它收到手边（旁边有钓竿架），让它去和堵门的那辆谈一谈；手里有枪的话，朝堵门的那辆开几枪也行。",
            "谈判结束，墙也没了。出口已开，从南边的缺口走出去，看看你到底绕到了哪里。",
            "欢迎回到走廊的起点。是的，那两个房间一直是同一个地方。结业证书（隐形）已发放，6 秒后返回大厅。",
            "步枪已装备。扣扳机射击，子弹无限，后坐力只踢枪不踢你。B/Y 把它丢掉。本馆建议只射坦克和箱子，鸭子会记仇。",
            "步枪已装备。按左键射击，子弹无限，后坐力只踢枪不踢你。F 把它丢掉。本馆建议只射坦克和箱子，鸭子会记仇。",
            "温馨提示：坦克属于一碰到手就会爆炸的鱼类。它大约 10 秒后会重新长回水里。",
            "钓竿已丢下。点一下就能捡回来；掉到够不到的地方，它会自己回到架子上。"
        };

        private static readonly string[] Neutral =
        {
            "欢迎来到附馆。按住扳机或鼠标左键抓起木箱，看向远处再松手：它会保持视角大小并放大，质量随体积增加。让压力板达到 60 公斤即可开门。",
            "已抓取。木箱会移到视线落点，越远越大；松手后按新尺寸计算质量。",
            "重量不足。抓起木箱，看向更远处再松手，使它变大变重。",
            "压力板已激活，大门开启。",
            "这里是钓鱼厅。钥匙在高台上，无法直接拿到。钓竿在入口右侧的架子上，点击即可装备。",
            "钓竿已装备。用射线对准目标，按住扳机并挥动手柄，松开扳机即抛出，挥得越快抛得越远。转动手腕或按住 A/X 收线。按 B/Y 放下钓到的物体，再按一次丢下钓竿。",
            "钓竿已装备。按住左键蓄力，蓄力越久抛得越远，对准目标松开。滚动滚轮或按住空格收线。按 F 放下钓到的物体，再按一次丢下钓竿。",
            "已钩住。收线时物体会被拉近，并按视角同步缩小。",
            "钓到的是靴子，它会自动脱钩。钥匙在高台上。",
            "已钓到钥匙，它在拉近时缩小了。插槽在西墙门边，只接受约 60 厘米的钥匙。",
            "这不是钥匙。插槽只接受钥匙。",
            "钥匙太小。抓住钥匙，看向更远处使其放大后再放入。",
            "钥匙太大。抓住钥匙，看向更近处使其缩小后再放入。",
            "尺寸正确。西侧走廊已开放，请前往鸭子房间。",
            "尺寸判断任务：五只鸭子在你眼中一样大，但真实尺寸各不相同。请站在门口，点击真实尺寸最大的那只，注意它们离你多远。",
            "不对。这只鸭子离你较近，所以只是看起来一样大。请再试一次。",
            "正确，最远的鸭子真实尺寸最大。现在它们并排站好：从门口看一样大，实际最大的约为最小的三倍。判断大小要靠距离线索（地板纹理、透视、双眼视差）。之后可以随意点击鸭子。请沿走廊继续前进，行走时请看向前方。",
            "已到达测验地点，测验马上开始。",
            "空间定向任务：请凭感觉指向你最初进入本馆的位置，按扳机或左键确认。",
            "最后一个问题，请在面板上选择答案。",
            "任务完成，感谢参与。6 秒后返回大厅。",
            "物体掉出场景，已恢复到初始位置。",
            "请看向前方，沿走廊继续前进。",
            "最终任务：出口被一辆坦克堵住。用钓竿把地上水坑中的小坦克收到手边，它碰到手就会引爆并炸开出口；也可以朝堵门的坦克开几枪。钓竿架就在旁边。",
            "出口已炸开。请从南侧缺口离开测验室。",
            "你已回到起点附近的走廊，两个房间其实位于同一位置。任务完成，6 秒后返回大厅。",
            "步枪已装备。按扳机射击，子弹无限，命中可推动物体。按 B/Y 丢下步枪。",
            "步枪已装备。按左键射击，子弹无限，命中可推动物体。按 F 丢下步枪。",
            "坦克被收到手边时会爆炸，约 10 秒后重新出现。",
            "钓竿已丢下。点击即可捡回；若掉到无法到达的位置，它会自动回到架子上。"
        };

        private static readonly DepthLabNova.Emotion[] Emotions =
        {
            DepthLabNova.Emotion.Happy, DepthLabNova.Emotion.Curious, DepthLabNova.Emotion.Thinking,
            DepthLabNova.Emotion.Excited, DepthLabNova.Emotion.Curious, DepthLabNova.Emotion.Happy,
            DepthLabNova.Emotion.Happy, DepthLabNova.Emotion.Excited, DepthLabNova.Emotion.Encouraging,
            DepthLabNova.Emotion.Happy, DepthLabNova.Emotion.Thinking, DepthLabNova.Emotion.Thinking,
            DepthLabNova.Emotion.Thinking, DepthLabNova.Emotion.Excited, DepthLabNova.Emotion.Curious,
            DepthLabNova.Emotion.Encouraging, DepthLabNova.Emotion.Happy, DepthLabNova.Emotion.Neutral,
            DepthLabNova.Emotion.Curious, DepthLabNova.Emotion.Neutral, DepthLabNova.Emotion.Excited,
            DepthLabNova.Emotion.Encouraging, DepthLabNova.Emotion.Neutral,
            DepthLabNova.Emotion.Curious, DepthLabNova.Emotion.Excited, DepthLabNova.Emotion.Happy, DepthLabNova.Emotion.Excited, DepthLabNova.Emotion.Excited, DepthLabNova.Emotion.Thinking, DepthLabNova.Emotion.Neutral
        };

        /// <summary>CSV ids for the "nova" event target column.</summary>
        private static readonly string[] Ids =
        {
            "lobby_intro", "crate_grabbed", "plate_progress", "plate_latched", "hall_intro", "rod_equipped_xr",
            "rod_equipped_desktop", "hooked", "boot", "caught", "socket_wrong", "socket_too_small", "socket_too_big",
            "socket_ok", "room_a", "duck_wrong", "duck_ok", "room_b", "pointing_prompt", "probe_question",
            "probe_done", "respawn", "look_back",
            "finale_intro", "finale_blast", "finale_done", "rifle_equipped_xr", "rifle_equipped_desktop", "tank_boom", "rod_dropped"
        };

        private static readonly string[] StageIds =
            { "plate", "fish", "socket", "ducks", "walk", "point", "probe", "finale", "escape", "done" };

        public static int Count => Absurd.Length;
        public static int NeutralCount => Neutral.Length;
        public static int EmotionCount => Emotions.Length;
        public static int IdCount => Ids.Length;

        public static string Key(AbsurdCue cue, bool absurdTone)
        {
            int index = (int)cue;
            string[] lines = absurdTone ? Absurd : Neutral;
            return index >= 0 && index < lines.Length ? lines[index] : string.Empty;
        }

        public static DepthLabNova.Emotion Emotion(AbsurdCue cue)
        {
            int index = (int)cue;
            return index >= 0 && index < Emotions.Length ? Emotions[index] : DepthLabNova.Emotion.Neutral;
        }

        public static string Id(AbsurdCue cue)
        {
            int index = (int)cue;
            return index >= 0 && index < Ids.Length ? Ids[index] : "unknown";
        }

        public static string StageId(AbsurdStage stage)
        {
            int index = (int)stage;
            return index >= 0 && index < StageIds.Length ? StageIds[index] : "unknown";
        }

        /// <summary>What the hint button repeats for the current stage.</summary>
        public static AbsurdCue HintFor(AbsurdStage stage, bool rodEquipped, bool xr, bool reachedRoomA)
        {
            switch (stage)
            {
                case AbsurdStage.Plate: return AbsurdCue.LobbyIntro;
                case AbsurdStage.Fish:
                    if (!rodEquipped) return AbsurdCue.HallIntro;
                    return xr ? AbsurdCue.RodEquippedXR : AbsurdCue.RodEquippedDesktop;
                case AbsurdStage.Socket: return AbsurdCue.Caught;
                case AbsurdStage.Ducks: return reachedRoomA ? AbsurdCue.RoomA : AbsurdCue.SocketOk;
                case AbsurdStage.Walk: return AbsurdCue.DuckOk;
                case AbsurdStage.Point: return AbsurdCue.PointingPrompt;
                case AbsurdStage.Probe: return AbsurdCue.ProbeQuestion;
                case AbsurdStage.Finale: return AbsurdCue.FinaleIntro;
                case AbsurdStage.Escape: return AbsurdCue.FinaleBlast;
                case AbsurdStage.Done: return AbsurdCue.FinaleDone;
                default: return AbsurdCue.ProbeDone;
            }
        }

        public static IEnumerable<string> AllKeys()
        {
            foreach (string line in Absurd) yield return line;
            foreach (string line in Neutral) yield return line;
        }
    }
}
