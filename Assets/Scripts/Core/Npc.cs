using System;
using System.Collections.Generic;

namespace SonTob.Core
{
    /// <summary>
    /// 정해진 한 바퀴 길을 도는 사람(또는 고양이). 내가 1걸음 쓸 때마다 멈추거나 한 칸 또는 두 칸 간다.
    /// 다음 걸음에 몇 칸 갈지는 미리 정해 두어 화면이 머리 위에 보여 줄 수 있다.
    /// 눈은 가는 방향 앞 SightLength칸이고, 멈춰 있으면 마지막으로 간 방향을 본다.
    /// </summary>
    public class Npc
    {
        public readonly NpcSpec Spec;
        public Pos Pos;
        public Dir Facing;
        readonly Pos[] loop;
        readonly Random rng;
        int index;

        /// <summary>다음 걸음에 갈 칸 수(0 멈춤, 1, 2).</summary>
        public int Planned { get; private set; }

        public string Name { get { return Spec.Name; } }
        public int LoopLength { get { return loop.Length; } }

        public Npc(NpcSpec spec, Random rng)
        {
            Spec = spec;
            this.rng = rng ?? new Random(0);
            loop = spec.Loop;
            index = spec.RandomStart ? this.rng.Next(loop.Length) : 0;
            Pos = loop[index];
            Facing = DirBetween(Pos, loop[(index + 1) % loop.Length], Dir.PlusX);
            Planned = Roll();
        }

        static Dir DirBetween(Pos from, Pos to, Dir fallback)
        {
            Dir d;
            return Dirs.TryFromDelta(to - from, out d) ? d : fallback;
        }

        int Roll()
        {
            var pace = Spec.Pace;
            int r = rng.Next(100);
            if (r < pace[0]) return 0;
            if (r < pace[0] + pace[1]) return 1;
            return 2;
        }

        Pos At(int k) { return loop[(index + k) % loop.Length]; }

        /// <summary>다음 걸음에 설 칸.</summary>
        public Pos NextPos() { return At(Planned); }

        /// <summary>다음 걸음에 볼 방향.</summary>
        public Dir NextFacing() { return Planned == 0 ? Facing : DirBetween(At(Planned - 1), At(Planned), Facing); }

        /// <summary>한 걸음: 정해 둔 칸 수만큼 길을 따라 가고, 다음 걸음 칸 수를 새로 정한다.</summary>
        public void Step()
        {
            var nextFacing = NextFacing();
            index = (index + Planned) % loop.Length;
            Pos = loop[index];
            Facing = nextFacing;
            Planned = Roll();
        }

        public List<Pos> Sight(MapData map, int length) { return SightLine(map, Pos, Facing, length); }

        /// <summary>다음 걸음에 볼 칸들(화면의 점선 칸).</summary>
        public List<Pos> NextSight(MapData map, int length) { return SightLine(map, NextPos(), NextFacing(), length); }

        /// <summary>앞으로 곧게 length칸. 길이 아닌 칸(막힌 칸 · 개구멍 · 지도 밖)에서 끊긴다.</summary>
        public static List<Pos> SightLine(MapData map, Pos from, Dir facing, int length)
        {
            var result = new List<Pos>();
            var p = from;
            for (int i = 0; i < length; i++)
            {
                p = p + facing.Step();
                if (map.BlocksSight(p)) break;
                result.Add(p);
            }
            return result;
        }
    }
}
