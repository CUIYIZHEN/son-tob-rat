using System;
using System.Collections.Generic;
using NUnit.Framework;
using SonTob.Core;

namespace SonTob.Tests
{
    /// <summary>밤을 처음부터 같은 수로 다시 돌려 보는 도우미. 고양이 길이 정해져 있어 결과가 늘 같습니다.</summary>
    static class NightSearch
    {
        public static NightPhase Replay(List<Move> moves)
        {
            var night = new NightPhase(new GameConfig(), Village.CreateMap());
            foreach (var m in moves) night.Apply(m);
            return night;
        }

        static List<Move> Plus(List<Move> seq, Move m) { var l = new List<Move>(seq); l.Add(m); return l; }

        /// <summary>안전하게 손톱을 먹을 수 있는 걸음들을 모두 구한다. 달리기를 안 쓰면 walkOnly.</summary>
        public static SortedSet<int> SafeFinishes(bool walkOnly, out List<Move> fastest)
        {
            var finishes = new SortedSet<int>();
            fastest = null;
            var layer = new Dictionary<Pos, List<Move>>();
            var start = new NightPhase(new GameConfig(), Village.CreateMap());
            layer[start.Player] = new List<Move>();
            for (int t = 0; t < start.Config.NightSteps; t++)
            {
                var next = new Dictionary<Pos, List<Move>>();
                foreach (var kv in layer)
                {
                    var now = Replay(kv.Value);
                    var options = new List<Move>();
                    foreach (var m in now.Candidates()) if (!walkOnly || m.Kind == MoveKind.Walk) options.Add(m);
                    options.Add(new Move { Kind = MoveKind.Wait, Target = now.Player, Middle = now.Player });
                    if (now.CanEat) options.Add(now.ActHere());
                    foreach (var m in options)
                    {
                        var seq = Plus(kv.Value, m);
                        var after = Replay(seq);
                        if (after.Ended != EndReason.None) continue;
                        if (after.Eaten)
                        {
                            if (finishes.Add(after.EatenAt) && (fastest == null || seq.Count < fastest.Count)) fastest = seq;
                            continue;
                        }
                        if (!next.ContainsKey(after.Player)) next[after.Player] = seq;
                    }
                }
                layer = next;
            }
            return finishes;
        }

        public static List<Move> WalkTo(MapData map, Pos from, Pos to, bool dogHoles = true)
        {
            var moves = new List<Move>();
            var cur = from;
            foreach (var p in map.Path(from, to, dogHoles))
            {
                Dir d;
                Dirs.TryFromDelta(p - cur, out d);
                moves.Add(new Move { Kind = MoveKind.Walk, Dir = d, Target = p, Middle = p });
                cur = p;
            }
            return moves;
        }

        public static Move Wait() { return new Move { Kind = MoveKind.Wait }; }
        public static Move Act() { return new Move { Kind = MoveKind.Act }; }
    }

    public class MapTests
    {
        static readonly Pos Hole = new Pos(4, 4);
        static readonly Pos Sarang = new Pos(8, 10), Magu = new Pos(14, 14), Gotgan = new Pos(2, 3);

        [Test]
        public void MapIsTheV48Band()
        {
            var map = Village.CreateMap();
            Assert.AreEqual(17, map.Width);
            Assert.AreEqual(17, map.Height);
            int walk = 0, holes = 0;
            for (int y = 0; y < 17; y++)
                for (int x = 0; x < 17; x++)
                {
                    var p = new Pos(x, y);
                    bool band = Math.Abs(x - y) <= 4 && x + y >= 4 && x + y <= 29;
                    Assert.AreEqual(band, map.InMap(p), p.ToString());
                    if (map.Walkable(p, true)) walk++;
                    if (map.TileAt(p) == Tile.DogHole) holes++;
                }
            Assert.AreEqual(78, walk);
            Assert.AreEqual(3, holes);
        }

        [Test]
        public void EveryWalkableTileIsReachableEvenWithoutDogHoles()
        {
            var map = Village.CreateMap();
            Assert.AreEqual(78, map.Distances(Hole, true).Count);
            Assert.AreEqual(75, map.Distances(Hole, false).Count);
        }

        [Test]
        public void KeyTilesAreWhereTheDocumentPutsThem()
        {
            var map = Village.CreateMap();
            Assert.AreEqual(Hole, map.Mark(Village.RatHole));
            Assert.AreEqual(new Pos(7, 10), map.Mark(Village.NailMark));
            Assert.AreEqual(Sarang, map.Mark('a'));
            Assert.AreEqual(Magu, map.Mark('b'));
            Assert.AreEqual(Gotgan, map.Mark('c'));
            foreach (var p in new[] { new Pos(4, 7), new Pos(9, 8), new Pos(10, 11) })
                Assert.AreEqual(Tile.DogHole, map.TileAt(p));
            foreach (var p in new[] { new Pos(5, 7), new Pos(13, 11), new Pos(12, 15) })
                Assert.AreEqual('D', map.CharAt(p));   // 중문, 협문, 대문은 열려 있다
            // 안채 ㄱ자, 바위, 우물, 연못은 막힌 칸
            foreach (var p in new[] { new Pos(5, 4), new Pos(6, 4), new Pos(7, 4), new Pos(7, 5), new Pos(3, 6), new Pos(4, 2), new Pos(7, 11) })
                Assert.AreEqual(Tile.Blocked, map.TileAt(p), p.ToString());
        }

        [Test]
        public void WalkingDistancesMatchTheDocumentTable()
        {
            var map = Village.CreateMap();
            var fromHole = map.Distances(Hole, false);
            Assert.AreEqual(20, fromHole[Magu]);
            Assert.AreEqual(3, fromHole[Gotgan]);
            Assert.AreEqual(10, fromHole[Sarang]);
            Assert.AreEqual(23, map.Distances(Gotgan, false)[Magu]);
            Assert.AreEqual(13, map.Distances(Gotgan, false)[Sarang]);
            Assert.AreEqual(10, map.Distances(Magu, false)[Sarang]);
            Assert.AreEqual(9, map.Distances(Hole, true)[new Pos(7, 10)]);
        }

        [Test]
        public void TourOfTheThreeMissionsIsTwentySixTilesFromRatHole()
        {
            var map = Village.CreateMap();
            var stops = new List<Pos>();
            foreach (var c in Village.TheLord.Missions) stops.Add(map.Mark(c));
            Assert.AreEqual(26, map.ShortestTour(Hole, stops, false));
        }

        [Test]
        public void SightStopsAtBuildingsWallsAndDogHoles()
        {
            var map = Village.CreateMap();
            Assert.AreEqual(0, Npc.SightLine(map, new Pos(4, 4), Dir.PlusX, 3).Count);   // (5,4) 안채
            Assert.AreEqual(0, Npc.SightLine(map, new Pos(4, 6), Dir.PlusY, 3).Count);   // (4,7) 개구멍
            Assert.AreEqual(1, Npc.SightLine(map, new Pos(5, 6), Dir.MinusX, 3).Count);  // (4,6) 다음 (3,6) 바위
            Assert.AreEqual(3, Npc.SightLine(map, new Pos(5, 8), Dir.MinusY, 3).Count);  // 열린 중문 (5,7)을 지나 (5,6) (5,5)까지 본다
            Assert.AreEqual(0, Npc.SightLine(map, new Pos(4, 3), Dir.MinusY, 3).Count);  // (4,2) 우물
        }

        [Test]
        public void WalkingCannotEnterDogHoleButRunningCan()
        {
            var map = Village.CreateMap();
            var moves = MoveRules.Candidates(map, new Pos(4, 6), false);
            Assert.IsFalse(moves.Exists(m => m.Kind == MoveKind.Walk && m.Target == new Pos(4, 7)));
            Assert.IsTrue(moves.Exists(m => m.Kind == MoveKind.Run && m.Target == new Pos(4, 8)));
            // 밤의 쥐는 걸어서 지난다
            Assert.IsTrue(MoveRules.Candidates(map, new Pos(4, 6), true).Exists(m => m.Kind == MoveKind.Walk && m.Target == new Pos(4, 7)));
        }
    }

    public class PeopleTests
    {
        [Test]
        public void LoopsAreClosedRoadsWithTheDocumentLengths()
        {
            var map = Village.CreateMap();
            var lengths = new Dictionary<string, int>
            {
                { "찬모", 8 }, { "글벗 아이", 30 }, { "장꾼", 6 }, { "농부", 14 }, { "진짜 도령", 22 },
            };
            var specs = Village.DayNpcs(new GameConfig());
            specs.Add(Village.CatSpec());
            lengths["고양이"] = 30;
            foreach (var spec in specs)
            {
                Assert.AreEqual(lengths[spec.Name], spec.Loop.Length, spec.Name);
                for (int i = 0; i < spec.Loop.Length; i++)
                {
                    var a = spec.Loop[i];
                    var b = spec.Loop[(i + 1) % spec.Loop.Length];
                    Assert.AreEqual(Tile.Road, map.TileAt(a), spec.Name + " " + a);
                    Assert.AreEqual(1, a.Manhattan(b), spec.Name + " " + a + "→" + b);
                }
            }
        }

        [Test]
        public void OnlyTheFriendTakesTwoSteps()
        {
            foreach (var spec in Village.DayNpcs(new GameConfig()))
            {
                Assert.AreEqual(100, spec.Pace[0] + spec.Pace[1] + spec.Pace[2], spec.Name);
                Assert.AreEqual(spec.Name == "글벗 아이", spec.Pace[2] > 0, spec.Name);
                Assert.IsTrue(spec.RandomStart, spec.Name);
            }
        }

        [Test]
        public void PeopleStartOnRandomTilesOfTheirLoop()
        {
            var starts = new HashSet<Pos>();
            for (int seed = 0; seed < 40; seed++)
            {
                var day = new DayPhase(new GameConfig(), Village.CreateMap(), 0, new Random(seed));
                var friend = day.Npcs.Find(n => n.Name == "글벗 아이");
                Assert.IsTrue(Array.IndexOf(friend.Spec.Loop, friend.Pos) >= 0);
                starts.Add(friend.Pos);
            }
            Assert.Greater(starts.Count, 10);
        }

        [Test]
        public void ThePreviewShowsWhereEachPersonGoesNext()
        {
            var day = new DayPhase(new GameConfig(), Village.CreateMap(), 0, new Random(7));
            for (int step = 0; step < 40; step++)
            {
                var expect = new List<Pos>();
                var facing = new List<Dir>();
                foreach (var n in day.Npcs) { expect.Add(n.NextPos()); facing.Add(n.NextFacing()); }
                foreach (var n in day.Npcs) n.Step();
                for (int i = 0; i < day.Npcs.Count; i++)
                {
                    Assert.AreEqual(expect[i], day.Npcs[i].Pos, day.Npcs[i].Name);
                    Assert.AreEqual(facing[i], day.Npcs[i].Facing, day.Npcs[i].Name);
                }
            }
        }

        [Test]
        public void SameSeedSamePeople()
        {
            var a = new DayPhase(new GameConfig(), Village.CreateMap(), 0, new Random(3));
            var b = new DayPhase(new GameConfig(), Village.CreateMap(), 0, new Random(3));
            for (int i = 0; i < 10; i++) { foreach (var n in a.Npcs) n.Step(); foreach (var n in b.Npcs) n.Step(); }
            for (int i = 0; i < a.Npcs.Count; i++) Assert.AreEqual(a.Npcs[i].Pos, b.Npcs[i].Pos);
        }

        [Test]
        public void CatStartsAtNineSixAndWalksOneTileEachStep()
        {
            var cat = new Npc(Village.CatSpec(), null);
            Assert.AreEqual(new Pos(9, 6), cat.Pos);
            cat.Step();
            Assert.AreEqual(new Pos(8, 6), cat.Pos);
            for (int i = 1; i < 30; i++) cat.Step();
            Assert.AreEqual(new Pos(9, 6), cat.Pos);
        }

        [Test]
        public void CatNeverSeesTheRatHole()
        {
            var night = new NightPhase(new GameConfig(), Village.CreateMap());
            for (int i = 0; i < 30; i++)
            {
                Assert.IsFalse(night.CatCone().Contains(night.Hole), "step " + i);
                night.CatNpc.Step();
            }
        }
    }

    public class NightTests
    {
        [Test]
        public void BonusFollowsTheFormula()
        {
            var c = new GameConfig();
            Assert.AreEqual(3, c.NightBonus(6));
            Assert.AreEqual(3, c.NightBonus(10));
            Assert.AreEqual(2, c.NightBonus(11));
            Assert.AreEqual(2, c.NightBonus(14));
            Assert.AreEqual(1, c.NightBonus(18));
            Assert.AreEqual(0, c.NightBonus(19));
        }

        [Test]
        public void WalkingStraightToTheNailGetsCaughtWithinThreeSteps()
        {
            var night = new NightPhase(new GameConfig(), Village.CreateMap());
            foreach (var m in NightSearch.WalkTo(night.Map, night.Hole, night.NailTile))
            {
                night.Apply(m);
                if (night.Ended != EndReason.None) break;
            }
            Assert.AreEqual(EndReason.CaughtByCat, night.Ended);
            Assert.LessOrEqual(night.StepsUsed, 3);
        }

        [Test]
        public void FastestSafeFinishIsSixWithBonusThree()
        {
            List<Move> fastest;
            var finishes = NightSearch.SafeFinishes(false, out fastest);
            Assert.AreEqual(6, finishes.Min);
            Assert.AreEqual(3, new GameConfig().NightBonus(finishes.Min));
        }

        [Test]
        public void WalkingAndWaitingOnlyFinishesAtTwelve()
        {
            List<Move> fastest;
            var finishes = NightSearch.SafeFinishes(true, out fastest);
            Assert.AreEqual(12, finishes.Min);
        }

        [Test]
        public void WaitingAllNightEndsInSunriseNotCaught()
        {
            var night = new NightPhase(new GameConfig(), Village.CreateMap());
            for (int i = 0; i < 22; i++) night.Apply(NightSearch.Wait());
            Assert.AreEqual(EndReason.Sunrise, night.Ended);
            Assert.AreEqual(22, night.StepsUsed);
        }

        [Test]
        public void EatingButtonIsOnlyOnTheNailTile()
        {
            var night = new NightPhase(new GameConfig(), Village.CreateMap());
            Assert.IsFalse(night.CanEat);
            Assert.AreEqual(MoveKind.Wait, night.ActHere().Kind);
            night.Player = night.NailTile;
            Assert.IsTrue(night.CanEat);
            Assert.AreEqual(MoveKind.Act, night.ActHere().Kind);
        }
    }

    public class DayTests
    {
        /// <summary>사람 없는 낮(또는 손으로 정한 사람만 있는 낮).</summary>
        static DayPhase EmptyDay(int bonus = 0, GameConfig config = null)
        {
            var day = new DayPhase(config ?? new GameConfig(), Village.CreateMap(), bonus, new Random(1));
            day.Npcs.Clear();
            return day;
        }

        /// <summary>한 칸에 서서 dir 쪽만 보는 사람.</summary>
        static Npc Watcher(Pos at, Pos lookingTo, bool realLord = false)
        {
            var spec = new NpcSpec { Name = realLord ? "진짜 도령" : "구경꾼", Loop = new[] { at, lookingTo }, Pace = new[] { 100, 0, 0 }, IsRealLord = realLord };
            return new Npc(spec, new Random(0));
        }

        static Move Walk(Pos from, Dir d) { return new Move { Kind = MoveKind.Walk, Dir = d, Target = from + d.Step(), Middle = from + d.Step() }; }
        static Move Run(Pos from, Dir d) { return new Move { Kind = MoveKind.Run, Dir = d, Target = from + d.Step() * 2, Middle = from + d.Step() }; }

        [Test]
        public void StepLimitIsTwentyPlusBonus()
        {
            Assert.AreEqual(20, EmptyDay().StepLimit);
            Assert.AreEqual(23, EmptyDay(3).StepLimit);
        }

        [Test]
        public void WalkingOnlyCannotFinishEvenWithFullBonus()
        {
            // 걷기만 하면 29걸음이 필요해서, 보너스를 다 받은 23걸음으로는 임무 셋을 못 끝낸다(달리기를 섞어야 한다).
            var day = EmptyDay(3);
            var order = new[] { new Pos(2, 3), new Pos(8, 10), new Pos(14, 14) };
            foreach (var stop in order)
            {
                foreach (var m in NightSearch.WalkTo(day.Map, day.Player, stop, false)) { if (!day.Finished && day.Ended == EndReason.None) day.Apply(m); }
                if (day.Ended == EndReason.None) day.Apply(day.ActHere());
            }
            Assert.IsFalse(day.Finished);
            Assert.AreEqual(EndReason.StepsOut, day.Ended);
        }

        [Test]
        public void WorkButtonIsOnlyOnAMissionTile()
        {
            var day = EmptyDay();
            Assert.IsFalse(day.CanWork);
            day.Player = new Pos(2, 3);
            Assert.IsTrue(day.CanWork);
            day.Apply(day.ActHere());
            Assert.IsTrue(day.Done[2]);
            Assert.AreEqual(2, day.JustDone);
            Assert.IsFalse(day.CanWork);
        }

        [Test]
        public void WalkingTheWholeTourTakesTwentyNineSteps()
        {
            var day = EmptyDay(0, new GameConfig { DaySteps = 30 });   // 걷는 길 자체를 재는 시험이라 걸음을 넉넉히 준다
            var order = new[] { new Pos(2, 3), new Pos(8, 10), new Pos(14, 14) };   // 곳간 → 사랑채 → 마구간
            foreach (var stop in order)
            {
                foreach (var m in NightSearch.WalkTo(day.Map, day.Player, stop, false)) day.Apply(m);
                day.Apply(day.ActHere());
            }
            Assert.IsTrue(day.Finished);
            Assert.AreEqual(29, day.StepsUsed);
            Assert.AreEqual(0, day.Suspicion);
        }

        [Test]
        public void RunningThroughADogHoleIsAllowedAndTurnsMeIntoFourLegs()
        {
            var day = EmptyDay();
            day.Player = new Pos(4, 6);
            Assert.IsFalse(day.Candidates().Exists(m => m.Kind == MoveKind.Walk && m.Target == new Pos(4, 7)));
            day.Apply(Run(day.Player, Dir.PlusY));
            Assert.AreEqual(new Pos(4, 8), day.Player);
            Assert.IsTrue(day.FourLegs);
            day.Apply(NightSearch.Wait());
            Assert.IsFalse(day.FourLegs);
        }

        [Test]
        public void RunningSeenByAPersonAddsFifty()
        {
            var day = EmptyDay();
            day.Player = new Pos(6, 8);
            day.Npcs.Add(Watcher(new Pos(6, 10), new Pos(6, 9)));   // (6,10)에서 위쪽(6,9)(6,8)을 본다
            day.Apply(Run(new Pos(6, 8), Dir.PlusX));                 // (7,8) → (8,8): 눈 밖
            Assert.AreEqual(0, day.Suspicion);
            day.Player = new Pos(4, 8);
            day.Apply(Run(day.Player, Dir.PlusX));                    // (5,8) → (6,8): (6,8)이 눈 안
            Assert.AreEqual(50, day.Suspicion);
            Assert.AreEqual(1, day.SawMe.Count);
        }

        [Test]
        public void WalkingInFrontOfAPersonIsSafe()
        {
            var day = EmptyDay();
            day.Npcs.Add(Watcher(new Pos(6, 10), new Pos(6, 9)));
            day.Player = new Pos(5, 8);
            day.Apply(Walk(day.Player, Dir.PlusX));   // (6,8)은 눈 안이지만 걷는다
            Assert.AreEqual(0, day.Suspicion);
        }

        [Test]
        public void TheRealLordSeeingMeWalkAddsFiftyOncePerMeeting()
        {
            var day = EmptyDay();
            day.Npcs.Add(Watcher(new Pos(6, 10), new Pos(6, 9), true));
            day.Player = new Pos(5, 8);
            day.Apply(Walk(day.Player, Dir.PlusX));   // (6,8)
            Assert.AreEqual(50, day.Suspicion);
            Assert.IsTrue(day.LordThinks);
            Assert.IsTrue(day.FirstLordMeeting);
            day.Apply(NightSearch.Wait());            // 같은 마주침이 이어짐
            Assert.AreEqual(50, day.Suspicion);
            day.Apply(Walk(day.Player, Dir.PlusX));   // (7,8): 눈 밖
            day.Apply(Walk(day.Player, Dir.MinusX));  // 다시 (6,8)
            Assert.AreEqual(100, day.Suspicion);
            Assert.AreEqual(EndReason.Suspicion, day.Ended);
        }

        [Test]
        public void TheRealLordSeeingFourLegsEndsTheDay()
        {
            var day = EmptyDay();
            day.Npcs.Add(Watcher(new Pos(6, 10), new Pos(6, 9), true));
            day.Player = new Pos(4, 8);
            day.Apply(Run(day.Player, Dir.PlusX));    // (6,8)에 네발로 선다
            Assert.AreEqual(EndReason.SeenAsRat, day.Ended);
        }

        [Test]
        public void RunningOutOfStepsBeforeThreeTasksFails()
        {
            var day = EmptyDay();
            for (int i = 0; i < 20; i++) day.Apply(NightSearch.Wait());
            Assert.AreEqual(EndReason.StepsOut, day.Ended);
        }
    }

    public class RunTests
    {
        [Test]
        public void EatingStartsTheDayWithBonusSteps()
        {
            List<Move> fastest;
            NightSearch.SafeFinishes(false, out fastest);
            var run = new GameRun(new GameConfig(), 5);
            foreach (var m in fastest) run.Apply(m);
            Assert.AreEqual(Phase.Day, run.Phase);
            Assert.AreEqual(3, run.Bonus);
            Assert.AreEqual(23, run.DayState.StepLimit);
            Assert.AreEqual(new Pos(4, 4), run.DayState.Player);
        }

        [Test]
        public void BeingCaughtAllowsRetryingTheNight()
        {
            var run = new GameRun(new GameConfig());
            foreach (var m in NightSearch.WalkTo(run.Map, run.Night.Hole, run.Night.NailTile))
            {
                run.Apply(m);
                if (run.NightFailed) break;
            }
            Assert.IsTrue(run.NightFailed);
            Assert.AreEqual(1, run.NightTries);
            run.RetryNight();
            Assert.AreEqual(2, run.NightTries);
            Assert.AreEqual(Phase.Night, run.Phase);
            Assert.AreEqual(0, run.Night.StepsUsed);
        }
    }
}
