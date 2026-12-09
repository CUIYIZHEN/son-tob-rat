using System;
using System.Collections.Generic;

namespace SonTob.Core
{
    /// <summary>
    /// 낮(기획서 2.2, 4.2): 도령으로 둔갑한 쥐가 남은 걸음 안에 임무 3개를 끝낸다. 순서는 자유.
    /// 모든 행동은 1걸음이고, 한 걸음마다 다섯 사람도 멈추거나 한 칸(글벗 아이만 두 칸까지) 간다.
    /// 달리면 그 걸음 동안 네발 상태가 되고, 그 모습이 사람 눈에 들면 의심 +50.
    /// 진짜 도령은 걷는 모습을 보아도 +50, 네발을 보면 바로 실패. 의심 100이면 실패.
    /// </summary>
    public class DayPhase
    {
        public readonly GameConfig Config;
        public readonly MapData Map;
        public readonly Lord As;
        public readonly List<Npc> Npcs = new List<Npc>();
        public readonly int StepLimit;

        public Pos Player;
        public int StepsUsed;
        public int Suspicion;
        public readonly bool[] Done;
        public EndReason Ended = EndReason.None;
        public bool Finished;
        public readonly List<string> Events = new List<string>();

        /// <summary>지금 네발 상태인가(방금 달렸다). 다음에 걷거나 기다리면 사람 모습으로 돌아온다.</summary>
        public bool FourLegs;
        /// <summary>마지막 걸음에 나를 들킨 사람들(화면의 느낌표 말풍선).</summary>
        public readonly List<Npc> SawMe = new List<Npc>();
        /// <summary>마지막 걸음에 진짜 도령이 걷는 나를 보았다(점 세 개 생각 말풍선).</summary>
        public bool LordThinks;
        /// <summary>처음으로 진짜 도령을 마주친 걸음(「나랑 닮은 사람이네.」).</summary>
        public bool FirstLordMeeting;
        /// <summary>마지막 걸음에 끝낸 임무(없으면 −1). 화면이 임무 컷을 보여 준다.</summary>
        public int JustDone = -1;

        bool lordSawLastStep;
        bool metLord;

        public DayPhase(GameConfig config, MapData map, int bonus, Random rng)
        {
            Config = config; Map = map; As = Village.TheLord;
            StepLimit = config.DaySteps + bonus;
            Player = map.Mark(Village.RatHole);
            Done = new bool[As.Missions.Length];
            if (rng == null) rng = new Random();
            foreach (var spec in Village.DayNpcs(config)) Npcs.Add(new Npc(spec, rng));
        }

        public int StepsLeft { get { return StepLimit - StepsUsed; } }
        public int DoneCount { get { int n = 0; foreach (var d in Done) if (d) n++; return n; } }

        public int MissionIndexAt(Pos p)
        {
            for (int i = 0; i < As.Missions.Length; i++)
                foreach (var q in Map.Marks(As.Missions[i])) if (q == p) return i;
            return -1;
        }

        public Pos MissionTile(int i) { return Map.Mark(As.Missions[i]); }

        /// <summary>지금 사람들이 보는 칸 전부(진짜 도령 포함).</summary>
        public HashSet<Pos> WatchedTiles()
        {
            var set = new HashSet<Pos>();
            foreach (var n in Npcs) foreach (var p in n.Sight(Map, Config.SightLength)) set.Add(p);
            return set;
        }

        /// <summary>다음 걸음에 사람들이 볼 칸 전부.</summary>
        public HashSet<Pos> NextWatchedTiles()
        {
            var set = new HashSet<Pos>();
            foreach (var n in Npcs) foreach (var p in n.NextSight(Map, Config.SightLength)) set.Add(p);
            return set;
        }

        public Npc RealLord()
        {
            foreach (var n in Npcs) if (n.Spec.IsRealLord) return n;
            return null;
        }

        /// <summary>후보 수. 달리기는 지금 눈에 든 칸을 지나거나 다음 걸음 눈에 들 칸에 서면 붉게(위험) 표시.</summary>
        public List<Move> Candidates()
        {
            var list = MoveRules.Candidates(Map, Player, false);
            var watched = WatchedTiles();
            var next = NextWatchedTiles();
            for (int i = 0; i < list.Count; i++)
            {
                var m = list[i];
                m.Risky = m.Kind == MoveKind.Run &&
                          (watched.Contains(m.Middle) || watched.Contains(m.Target) || next.Contains(m.Target));
                list[i] = m;
            }
            return list;
        }

        public bool CanWork { get { int i = MissionIndexAt(Player); return i >= 0 && !Done[i]; } }

        /// <summary>「임무하기」(임무 칸 위에서만) 또는 「기다리기」.</summary>
        public Move ActHere()
        {
            return new Move { Kind = CanWork ? MoveKind.Act : MoveKind.Wait, Target = Player, Middle = Player };
        }

        public string ActLabel()
        {
            int i = MissionIndexAt(Player);
            return i >= 0 && !Done[i] ? As.MissionNames[i] + " · " + As.MissionActs[i] : "기다리기";
        }

        static bool Sees(Npc n, MapData map, int length, Pos p) { return n.Sight(map, length).Contains(p); }

        public void Apply(Move m)
        {
            if (Ended != EndReason.None || Finished) return;
            Events.Clear();
            SawMe.Clear();
            LordThinks = false;
            FirstLordMeeting = false;
            JustDone = -1;

            // 달리는 동안 지난 칸은 움직이기 전의 눈으로 본다.
            var seenRunning = new List<Npc>();
            if (m.Kind == MoveKind.Run)
                foreach (var n in Npcs)
                {
                    var sight = n.Sight(Map, Config.SightLength);
                    if (sight.Contains(m.Middle) || sight.Contains(m.Target)) seenRunning.Add(n);
                }

            switch (m.Kind)
            {
                case MoveKind.Walk:
                    Player = m.Target; FourLegs = false;
                    break;
                case MoveKind.Run:
                    Player = m.Target; FourLegs = true;
                    break;
                case MoveKind.Act:
                    FourLegs = false;
                    int mi = MissionIndexAt(Player);
                    if (mi >= 0 && !Done[mi])
                    {
                        Done[mi] = true;
                        JustDone = mi;
                        Events.Add(As.MissionNames[mi] + " 임무 끝: " + As.MissionActs[mi]);
                    }
                    break;
                default:
                    FourLegs = false;
                    break;
            }

            StepsUsed++;
            foreach (var n in Npcs) n.Step();

            // 걸음이 끝난 자리에서 다시 본다. 네발이면 들킨다.
            if (FourLegs)
                foreach (var n in Npcs)
                    if (!seenRunning.Contains(n) && Sees(n, Map, Config.SightLength, Player)) seenRunning.Add(n);

            var real = RealLord();
            bool lordSees = real != null && Sees(real, Map, Config.SightLength, Player);
            if (lordSees && !metLord) { metLord = true; FirstLordMeeting = true; }

            if (FourLegs && real != null && seenRunning.Contains(real))
            {
                SawMe.Add(real);
                Ended = EndReason.SeenAsRat;
                Events.Add("진짜 도령에게 네발로 뛰는 모습을 들켰다!");
                lordSawLastStep = lordSees;
                return;
            }

            if (seenRunning.Count > 0)
            {
                SawMe.AddRange(seenRunning);
                Suspicion += Config.RunSeenSuspicion;
                Events.Add("달리는 모습을 들켰다! 의심 +" + Config.RunSeenSuspicion);
            }
            else if (lordSees && !FourLegs && !lordSawLastStep)
            {
                // 진짜 도령에게 걷는 모습을 들킴. 같은 마주침이 이어지는 동안은 한 번만.
                SawMe.Add(real);
                LordThinks = true;
                Suspicion += Config.RealLordSuspicion;
                Events.Add("진짜 도령이 나를 보았다! 의심 +" + Config.RealLordSuspicion);
            }
            lordSawLastStep = lordSees;

            if (Suspicion >= Config.MaxSuspicion)
            {
                Suspicion = Config.MaxSuspicion;
                Ended = EndReason.Suspicion;
                return;
            }
            if (DoneCount == Done.Length) { Finished = true; return; }
            if (StepsUsed >= StepLimit) Ended = EndReason.StepsOut;
        }
    }
}
