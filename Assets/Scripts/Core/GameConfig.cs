using System;

namespace SonTob.Core
{
    /// <summary>
    /// 모든 난이도 수치. 기획서(2장 핵심 규칙, 5장 난이도 설계)와 같은 이름을 씁니다.
    /// 숫자를 바꿀 곳은 여기 한 곳뿐이고, 근거는 코드가 아니라 기획서에 적습니다.
    /// 프로토타입은 밤 1번과 낮 1번이며 난이도 선택은 없습니다.
    /// </summary>
    public class GameConfig
    {
        // 밤
        public int NightSteps = 22;          // 해가 뜨기 전 걸음
        public int BonusDivisor = 4;         // 남은 걸음 4당 낮 걸음 +1
        public int BonusCap = 3;             // 보너스 상한

        // 낮
        public int DaySteps = 20;            // 시작 남은 걸음 (보너스 전). 걷기만 하면 29걸음이라 보너스를 더해도 최소 6번은 달려야 한다
        public int SightLength = 3;          // 사람 · 고양이 · 쥐의 시선(칸)
        public int RunSeenSuspicion = 50;    // 달리는(네발) 모습을 사람 눈에 들키면
        public int RealLordSuspicion = 50;   // 진짜 도령에게 걷는 모습을 들키면
        public int MaxSuspicion = 100;       // 쥐불놀이
        public int GaugeCells = 10;          // 게이지는 10칸으로 보여 줌(1칸 = 10)

        // 사람들이 내 1걸음마다 멈춤 / 한 칸 / 두 칸 갈 확률(%) (기획서 4.2 표)
        public int[] CookPace = { 40, 60, 0 };      // 찬모
        public int[] FriendPace = { 10, 50, 40 };   // 글벗 아이 (두 칸은 글벗 아이만)
        public int[] VendorPace = { 20, 80, 0 };    // 장꾼
        public int[] FarmerPace = { 20, 80, 0 };    // 농부
        public int[] LordPace = { 30, 70, 0 };      // 진짜 도령

        /// <summary>밤에 쓴 걸음에 따른 낮 보너스: min(상한, ⌊(밤 걸음 − 쓴 걸음) ÷ 나누는 수⌋).</summary>
        public int NightBonus(int eatenAtStep)
        {
            int left = Math.Max(0, NightSteps - eatenAtStep);
            return Math.Min(BonusCap, left / BonusDivisor);
        }
    }
}
