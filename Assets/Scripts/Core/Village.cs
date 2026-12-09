using System.Collections.Generic;

namespace SonTob.Core
{
    /// <summary>낮에 둔갑하는 도령과 그의 임무 셋(기획서 4.2).</summary>
    public class Lord
    {
        public string Name = "도령";
        /// <summary>임무 칸 글자: a 사랑채 (8,10), b 마구간 (14,14), c 곳간 (2,3).</summary>
        public char[] Missions = { 'a', 'b', 'c' };
        public string[] MissionNames = { "사랑채", "마구간", "곳간" };
        public string[] MissionActs = { "글 읽는 척", "쥐덫 거두기", "쌀 내오기" };
        /// <summary>임무를 마칠 때의 컷 그림 이름(Resources/Art)과 자막(기획서 6.1).</summary>
        public string[] MissionCuts = { "cut_sarang", "cut_magu", "cut_gotgan" };
        public string[] MissionCaptions = { "도령 노릇도 쉽지 않구나.", "덫은 내가 치운다.", "내가 쌀을 구해 오마." };
    }

    /// <summary>
    /// 정해진 한 바퀴 길(Loop)을 도는 사람 또는 고양이.
    /// Pace는 내 1걸음마다 멈춤 / 한 칸 / 두 칸 갈 확률(%)입니다.
    /// </summary>
    public class NpcSpec
    {
        public string Name;
        public Pos[] Loop;                    // 한 바퀴 칸 목록(마지막 칸 다음은 첫 칸)
        public int[] Pace = { 0, 100, 0 };    // 멈춤 / 1칸 / 2칸 (%)
        public bool RandomStart;              // 판마다 길 위 무작위 칸에서 시작
        public bool IsRealLord;               // 진짜 도령: 걷는 모습도 의심, 네발이면 바로 실패
    }

    public static class Village
    {
        /// <summary>
        /// 도령 집 약도 v48. 17 × 17 격자 가운데 |x − y| ≤ 4, 4 ≤ x + y ≤ 29인 세로 띠가 지도이고 그 밖은 빈칸.
        /// x는 오른쪽 아래(↘), y는 왼쪽 아래(↙)로 늘어난다. 걸을 수 있는 칸 78(개구멍 3 포함).
        /// . 길, d 개구멍, D 문(중문 · 협문 · 대문), s 대문 밖 골목, R 쥐구멍, N 손톱,
        /// a b c 임무 칸(사랑채 · 마구간 · 곳간). 막힌 칸 글자는 MapData.BlockedChars.
        /// 쥐구멍에서 세 임무 칸을 도는 가장 짧은 걸음 길 L = 26 (걷기만, 개구멍 없이).
        /// </summary>
        public static readonly string[] MapRows =
        {
            "    T            ",
            "   ...           ",
            "  J.W.T          ",
            " Kc.....         ",
            "XK.GRGGG.        ",
            " ......G..       ",
            "  .r.......      ",
            "   #dD####..     ",
            "    .....d.EE    ",
            "     T.BB#..E.   ",
            "      .Na#.....  ",
            "       O.#d##D## ",
            "        ...T.....",
            "         ......M.",
            "          HH..b. ",
            "           HDHh  ",
            "            ss   ",
        };

        public const char RatHole = 'R';
        public const char NailMark = 'N';

        public static MapData CreateMap() { return new MapData(MapRows); }

        public static readonly Lord TheLord = new Lord();

        static Pos[] P(params int[] xy)
        {
            var list = new Pos[xy.Length / 2];
            for (int i = 0; i < list.Length; i++) list[i] = new Pos(xy[i * 2], xy[i * 2 + 1]);
            return list;
        }

        /// <summary>
        /// 네 마당을 크게 도는 30칸(안마당 → 중문 → 사랑마당 → 앞마당 → 협문 → 별채 마당).
        /// 고양이는 이 순서로 (9,6)에서 시작하고, 글벗 아이는 거꾸로 돈다.
        /// </summary>
        public static readonly Pos[] BigLoop = P(
            9, 6, 8, 6, 7, 6, 6, 6, 5, 6, 5, 7, 5, 8, 6, 8, 6, 9, 6, 10,
            7, 10, 8, 10, 8, 11, 8, 12, 9, 12, 10, 12, 10, 13, 11, 13, 12, 13, 13, 13,
            13, 12, 13, 11, 13, 10, 12, 10, 11, 10, 10, 10, 10, 9, 10, 8, 10, 7, 10, 6);

        /// <summary>고양이: 큰 길 30칸을 (9,6)에서 시작해 1걸음에 한 칸씩 돈다.</summary>
        public static NpcSpec CatSpec() { return new NpcSpec { Name = "고양이", Loop = BigLoop }; }

        static Pos[] Reversed(Pos[] loop)
        {
            var r = new Pos[loop.Length];
            for (int i = 0; i < loop.Length; i++) r[i] = loop[loop.Length - 1 - i];
            return r;
        }

        /// <summary>낮의 다섯 사람(기획서 4.2 표). 판마다 길 위 무작위 칸에서 시작한다.</summary>
        public static List<NpcSpec> DayNpcs(GameConfig c)
        {
            return new List<NpcSpec>
            {
                // 부엌을 한 바퀴: (2,3) → (4,3) → (4,5) → (2,5)
                new NpcSpec { Name = "찬모", Pace = c.CookPace, RandomStart = true,
                              Loop = P(2, 3, 3, 3, 4, 3, 4, 4, 4, 5, 3, 5, 2, 5, 2, 4) },
                // 네 마당을 크게, 고양이와 반대 방향
                new NpcSpec { Name = "글벗 아이", Pace = c.FriendPace, RandomStart = true, Loop = Reversed(BigLoop) },
                // 대문 앞마당 한 바퀴: (12,12) → (13,12) → (13,14) → (12,14)
                new NpcSpec { Name = "장꾼", Pace = c.VendorPace, RandomStart = true,
                              Loop = P(12, 12, 13, 12, 13, 13, 13, 14, 12, 14, 12, 13) },
                // 곳간 앞과 우물을 한 바퀴
                new NpcSpec { Name = "농부", Pace = c.FarmerPace, RandomStart = true,
                              Loop = P(2, 3, 3, 3, 3, 2, 3, 1, 4, 1, 5, 1, 5, 2, 5, 3, 4, 3, 4, 4, 4, 5, 3, 5, 2, 5, 2, 4) },
                // 안마당 (6,6)~(8,6)을 갔다 오고, 중문을 지나 사랑마당 (8,11)까지 갔다가 같은 길로 돌아온다
                new NpcSpec { Name = "진짜 도령", Pace = c.LordPace, RandomStart = true, IsRealLord = true,
                              Loop = P(6, 6, 7, 6, 8, 6, 7, 6, 6, 6, 5, 6, 5, 7, 5, 8, 6, 8, 6, 9, 6, 10,
                                       7, 10, 8, 10, 8, 11, 8, 10, 7, 10, 6, 10, 6, 9, 6, 8, 5, 8, 5, 7, 5, 6) },
            };
        }
    }
}
