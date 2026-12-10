using System.Collections.Generic;
using SonTob.Core;
using UnityEngine;

namespace SonTob.Game
{
    /// <summary>
    /// 화면 전체. 규칙은 SonTob.Core에 있고, 여기서는 그리기와 입력만 합니다.
    /// 씬에 아무것도 없어도 Bootstrap이 이 컴포넌트를 만듭니다.
    /// 흐름: 제목(설화 한 줄) → 조작 방법(처음 한 번) → 밤 → (먹으면) 2초 새벽 → 낮(임무마다 컷) → 끝.
    /// 지도는 Resources/Art/map_day.png 한 장을 배경으로 깔고, 칸 위 표시와 캐릭터만 코드가 그린다.
    /// </summary>
    public class GameView : MonoBehaviour
    {
        enum Mode { Title, Tutorial, Playing, Dawn, MissionCut, End }

        // 색 (낮 / 밤)
        static readonly Color DayGround = new Color(0.86f, 0.80f, 0.66f);
        static readonly Color DayBlocked = new Color(0.62f, 0.66f, 0.48f);   // 막힌 칸 바닥: 풀숲
        static readonly Color DayWall = new Color(0.55f, 0.47f, 0.40f);
        static readonly Color NightGround = new Color(0.24f, 0.27f, 0.38f);
        static readonly Color NightBlocked = new Color(0.14f, 0.17f, 0.22f);
        static readonly Color NightWall = new Color(0.30f, 0.32f, 0.42f);
        static readonly Color DogHoleCol = new Color(0.35f, 0.30f, 0.25f);
        static readonly Color HoleCol = new Color(0.08f, 0.06f, 0.05f);
        static readonly Color SightCol = new Color(1f, 0.45f, 0.65f);          // 사람 눈: 분홍(기획서 4.2)
        static readonly Color RealSightCol = new Color(0.92f, 0.18f, 0.18f);
        static readonly Color CatSightCol = new Color(0.95f, 0.15f, 0.15f);
        static readonly Color CatCol = new Color(0.65f, 0.45f, 0.80f);
        static readonly Color WalkCol = new Color(1f, 1f, 1f, 0.55f);
        static readonly Color RunCol = new Color(0.35f, 0.60f, 1f, 0.60f);
        static readonly Color RiskCol = new Color(1f, 0.15f, 0.15f, 0.70f);
        static readonly Color ActCol = new Color(1f, 0.85f, 0.2f, 0.9f);
        static readonly Color ShadowCol = new Color(0.10f, 0.08f, 0.06f, 0.45f);
        static readonly Color LordCol = new Color(0.25f, 0.42f, 0.85f);
        static readonly Color NailCol = new Color(1f, 0.93f, 0.55f);
        static readonly float[] BandAlpha = { 0.42f, 0.28f, 0.14f }; // 시선 띠: 멀수록 옅게

        static readonly Color[] MissionCols =
        {
            new Color(0.25f, 0.45f, 0.95f),   // 사랑채: 파랑
            new Color(1f, 0.50f, 0.15f),      // 마구간: 주황
            new Color(1f, 0.80f, 0.15f),      // 곳간: 노랑(UI 문서 1절)
        };

        const float DoubleTapSeconds = 0.3f;
        const float CutSeconds = 3f;      // 그림 컷 한 장(기획서 6.2)
        const float DawnSeconds = 2f;     // 먹은 뒤 아침이 될 때까지(기획서 4.1)

        // 지도 그림(map_day.png, 1070 × 1470)에서 칸 (x, y)의 가운데 = (MapU0 + (x − y) · MapHalfW, MapV0 + (x + y) · MapHalfH) 픽셀.
        // 그림의 타일 이음매에 칸 테두리를 맞춰 잰 값이다. 그림을 바꾸면 다시 잰다.
        const float MapU0 = 549.5f, MapV0 = 46.5f, MapHalfW = 89.5f, MapHalfH = 41.4f;

        Mode mode = Mode.Title;
        GameConfig config;
        GameRun run;

        Camera cam;
        Transform staticRoot, dynamicRoot;
        bool zoomOut;
        Vector3 camTarget;

        readonly List<string> toasts = new List<string>();
        float toastUntil;
        bool tutorialShown;   // 조작 설명 팝업은 앱을 켠 뒤 처음 시작할 때 한 번
        float dayHintUntil;   // 낮이 시작된 뒤 규칙 안내를 보여 주는 시간

        // 처음에는 설화 한 줄만(기획서 6.1). 밤 목표는 밤이 시작될 때 아래에, 낮 규칙은 새벽에 보여 준다.
        const string Legend = "제 몸에서 떨어진 것을 함부로 버리면,\n그걸 먹은 쥐가 어느 밤\n내 얼굴로 돌아온다고 했다.";
        const string NightGoal = "고양이를 피해 손톱을 먹자";
        const string DayRuleA = "임무 세 개를 끝내자. 달리다 들키면 의심 +50.";

        // 쥐가 바라보는 방향(밤에 앞 3칸만 보임)
        Dir ratFacing = Dir.PlusX;

        // 임무 컷과 새벽
        int cutMission = -1;
        float cutStart;
        float dawnStart;
        float endStart;
        const float EndImageSeconds = 2.5f;   // 끝 그림만 보여 주는 시간(누르면 바로 넘어감)

        // 해 뜨는 바뀜(화면 덮개가 서서히 걷힘)
        float fadeStart = -10f;
        Color fadeCol;
        const float FadeSeconds = 1.4f;

        bool doorHintShown;   // 「개구멍을 지나면 네 발 상태가 돼요」는 낮에 한 번
        // 머리 위 말풍선 한 줄(처음 진짜 도령을 마주칠 때)
        string myBubble;
        float myBubbleUntil;

        // 한 걸음 사이 미끄러지듯 옮겨 가는 그림(걸음마다 다시 그리므로 이전 칸을 기억해 둔다)
        const float GlideSeconds = 0.22f;
        readonly Dictionary<string, Pos> prevPos = new Dictionary<string, Pos>();
        readonly List<Glide> glides = new List<Glide>();
        float glideStart = -10f;
        struct Glide { public Transform T; public Vector3 Home, Delta; }

        // 두 번 누르기 판정을 기다리는 터치
        Dir? pendingDir;
        float pendingTime;

        // OnGUI
        float uiScale = 1f;
        GUIStyle sTitle, sBody, sSmall, sButton, sBig, sCaption, sRule;
        GUIStyle sButtonOff, sButtonReady, sBox, sPanelDay, sPanelNight;   // HUD 부품 그림(시트 5, 6)
        Font font;
        readonly List<Rect> hudRects = new List<Rect>();
        Texture2D white;

        void Awake()
        {
            Application.targetFrameRate = 60;
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.transform.position = new Vector3(0, -4.1f, -10);
            staticRoot = new GameObject("Map").transform;
            dynamicRoot = new GameObject("Pieces").transform;
            font = Resources.Load<Font>("Fonts/HUD");
            white = Texture2D.whiteTexture;
        }

        // ───────────────────────── 판 진행

        void StartRun()
        {
            config = new GameConfig();
            run = new GameRun(config);
            ResetPlayerView();
            zoomOut = false;
            BuildStatic();
            Refresh();
            if (!tutorialShown)
            {
                tutorialShown = true;   // 조작 방법 팝업은 앱을 켠 뒤 처음 시작할 때 한 번
                mode = Mode.Tutorial;
                return;
            }
            BeginPlaying();
        }

        void ResetPlayerView()
        {
            ratFacing = Dir.PlusX;
            pendingDir = null;
            doorHintShown = false;
            myBubble = null;
        }

        void BeginPlaying()
        {
            mode = Mode.Playing;
            fadeStart = Time.time; fadeCol = new Color(0.02f, 0.03f, 0.07f);
            Refresh();
            Toast(NightGoal, 5f);
        }

        void RetryNight()
        {
            run.RetryNight();
            ResetPlayerView();
            BuildStatic();
            Refresh();
            Toast(NightGoal, 3f);
        }

        void Play(Move m)
        {
            var before = run.Phase;
            if (m.Kind == MoveKind.Walk || m.Kind == MoveKind.Run) ratFacing = m.Dir;
            run.Apply(m);
            Toast(run.LastEvents);
            var d = run.DayState;
            if (before == Phase.Day && d != null)
            {
                if (d.FirstLordMeeting) { myBubble = "나랑 닮은 사람이네."; myBubbleUntil = Time.time + 3f; }
                if (d.JustDone >= 0)
                {
                    // 임무를 끝낸 바로 뒤에 그 임무의 컷을 한 번(기획서 6.1). 마지막 임무면 컷 다음에 끝 화면.
                    cutMission = d.JustDone;
                    cutStart = Time.time;
                    mode = Mode.MissionCut;
                    pendingDir = null;
                    Refresh();
                    return;
                }
            }
            if (run.Phase == Phase.Over) { mode = Mode.End; endStart = Time.time; Refresh(); return; }
            if (before == Phase.Night && run.Phase == Phase.Day)
            {
                // 먹었다: 쥐가 웅크리고 닭이 울며 어둠이 걷힌다. 2초 뒤 아침.
                mode = Mode.Dawn;
                dawnStart = Time.time;
                pendingDir = null;
                Refresh();
                return;
            }
            Refresh();
            if (run.Phase == Phase.Day) DogHoleHint();
        }

        void FinishMissionCut()
        {
            cutMission = -1;
            if (run.Phase == Phase.Over) { mode = Mode.End; endStart = Time.time; Refresh(); return; }
            mode = Mode.Playing;
            Refresh();
        }

        /// <summary>낮에 개구멍 옆 칸에 처음 설 때 한 번(기획서 6.1).</summary>
        void DogHoleHint()
        {
            if (doorHintShown) return;
            foreach (var dir in Dirs.All)
                if (run.Map.TileAt(run.DayState.Player + dir.Step()) == Tile.DogHole)
                {
                    doorHintShown = true;
                    Toast("개구멍을 지나면 네 발 상태가 돼요", 4f);
                    return;
                }
        }

        void FinishDawn()
        {
            mode = Mode.Playing;
            fadeStart = Time.time; fadeCol = new Color(1f, 0.93f, 0.75f);
            BuildStatic();
            Refresh();
            dayHintUntil = Time.time + 7f;
        }

        void Toast(List<string> lines, float seconds = 2.2f)
        {
            if (lines == null || lines.Count == 0) return;
            toasts.Clear(); toasts.AddRange(lines);
            toastUntil = Time.time + seconds;
        }

        void Toast(string line, float seconds = 2.2f)
        {
            toasts.Clear(); toasts.Add(line);
            toastUntil = Time.time + seconds;
        }

        // ───────────────────────── 좌표

        static Vector3 ToWorld(Pos p, float lift = 0f)
        {
            return new Vector3((p.X - p.Y) * 0.5f, -(p.X + p.Y) * 0.25f + lift, 0f);
        }

        static int Order(Pos p, int layer) { return (p.X + p.Y) * 20 + layer; }

        /// <summary>머리 위 말풍선(다음 걸음, 들킴)은 건물 가림 층보다 위에 그려 건물 뒤에 있어도 보이게 한다.</summary>
        static int Bubble(Pos p, int layer) { return 1000 + Order(p, layer); }

        static Vector3 ScreenVector(Dir d)
        {
            switch (d)
            {
                case Dir.PlusX: return new Vector3(0.5f, -0.25f, 0);
                case Dir.MinusX: return new Vector3(-0.5f, 0.25f, 0);
                case Dir.PlusY: return new Vector3(-0.5f, -0.25f, 0);
                default: return new Vector3(0.5f, 0.25f, 0);
            }
        }

        static float Angle(Dir d)
        {
            var v = ScreenVector(d);
            return Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        }

        SpriteRenderer Put(Transform parent, Sprite s, Vector3 pos, Color c, int order, float scale = 1f)
        {
            var go = new GameObject(s.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * scale;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s; r.color = c; r.sortingOrder = order;
            return r;
        }

        // 캐릭터 그림(tools/import_art.py)은 칸 폭 1유닛 = 256픽셀, 모두 화면 오른쪽을 보도록 그려 두었다.
        const float CharPpu = 256f;

        /// <summary>
        /// 캐릭터 한 명. 화면 아래로 가면(↘ ↙) 앞모습 name_front, 위로 가면(↗ ↖) 뒷모습 name_back,
        /// 화면 왼쪽으로 가면 좌우를 뒤집는다(UI 문서 5절). 그림이 없으면 null.
        /// </summary>
        SpriteRenderer PutChar(string name, Dir facing, Vector3 pos, int order)
        {
            bool front = facing == Dir.PlusX || facing == Dir.PlusY;
            var sprite = Art.Get(name + (front ? "_front" : "_back"), 0.5f, 0.04f, CharPpu);
            if (sprite == null) return null;
            var r = Put(dynamicRoot, sprite, pos, Color.white, order);
            r.flipX = FacesLeft(facing);
            return r;
        }

        /// <summary>아이콘 그림을 긴 변이 size 유닛이 되게 놓는다. 그림이 없으면 null.</summary>
        SpriteRenderer PutIcon(string name, Vector3 pos, float size, int order)
        {
            var t = Art.Tex(name);
            if (t == null) return null;
            var sprite = Art.Get(name, 0.5f, 0.5f, Mathf.Max(t.width, t.height) / size);
            return Put(dynamicRoot, sprite, pos, Color.white, order);
        }

        /// <summary>그림 파일 스프라이트를 놓습니다. 파일이 없으면 null(부르는 쪽이 도형으로 대신).</summary>
        SpriteRenderer PutArt(Transform parent, string art, float px, float py, Vector3 pos, Color c, int order, float scale = 1f, bool flip = false)
        {
            var sprite = Art.Get(art, px, py);
            if (sprite == null) return null;
            var r = Put(parent, sprite, pos, c, order, scale);
            r.flipX = flip;
            return r;
        }

        static bool FacesLeft(Dir d) { return ScreenVector(d).x < 0; }

        /// <summary>key 인물이 직전 그리기에서 있던 칸과 지금 칸의 화면 차이. 처음이면 0.</summary>
        Vector3 Track(string key, Pos cur)
        {
            Pos prev;
            var delta = Vector3.zero;
            if (prevPos.TryGetValue(key, out prev) && !prev.Equals(cur) && Mathf.Abs(prev.X - cur.X) + Mathf.Abs(prev.Y - cur.Y) <= 2)
                delta = ToWorld(prev) - ToWorld(cur);
            prevPos[key] = cur;
            return delta;
        }

        void AddGlide(Component c, Vector3 delta)
        {
            if (c == null || delta == Vector3.zero) return;
            var t = c.transform;
            t.localPosition += delta;
            glides.Add(new Glide { T = t, Home = t.localPosition - delta, Delta = delta });
        }

        void UpdateGlides()
        {
            if (glides.Count == 0) return;
            float k = Mathf.Clamp01((Time.time - glideStart) / GlideSeconds);
            k = 1f - (1f - k) * (1f - k);
            for (int i = 0; i < glides.Count; i++)
            {
                var g = glides[i];
                if (g.T != null) g.T.localPosition = g.Home + g.Delta * (1f - k);
            }
            if (k >= 1f) glides.Clear();
        }

        static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        bool NightShown { get { return run.Phase == Phase.Night || mode == Mode.Dawn || run.DayState == null; } }

        Pos PlayerPos() { return NightShown ? run.Night.Player : run.DayState.Player; }

        // ───────────────────────── 그리기

        static readonly Color NightMapTint = new Color(0.52f, 0.62f, 0.92f);

        void BuildStatic()
        {
            Clear(staticRoot);
            prevPos.Clear();
            var map = run.Map;
            bool night = run.Phase == Phase.Night;
            cam.backgroundColor = night ? new Color(0.05f, 0.06f, 0.12f) : new Color(0.91f, 0.88f, 0.81f);

            // 지도 그림 한 장(기획서 3장, UI 문서 2절). 칸 (0,0)의 가운데를 원점에 맞추고,
            // 가로는 칸 폭 1, 세로는 칸 높이 0.5가 되도록 늘린다.
            var mapTex = Art.Tex("map_day");
            if (mapTex != null)
            {
                float ppu = MapHalfW * 2f;    // 칸 폭(픽셀) = 1유닛
                var sprite = Art.Get("map_day", MapU0 / mapTex.width, 1f - MapV0 / mapTex.height, ppu);
                var bg = Put(staticRoot, sprite, Vector3.zero, night ? NightMapTint : Color.white, -100);
                bg.transform.localScale = new Vector3(1f, (MapHalfW * 2f) / (MapHalfH * 4f), 1f);
                BuildOccluders(mapTex.width, mapTex.height, night);
                return;
            }

            // 그림이 없을 때: 칸을 도형으로(길 = 흙색 마름모, 막힌 칸 = 풀숲 무늬와 낮은 블록, 개구멍 = 검은 구멍).
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    var p = new Pos(x, y);
                    var tile = map.TileAt(p);
                    if (tile == Tile.Outside) continue;
                    if (tile == Tile.Blocked)
                    {
                        Put(staticRoot, Shapes.Hatch, ToWorld(p), night ? NightBlocked : DayBlocked, Order(p, 0));
                        var wallCol = night ? NightWall : DayWall;
                        Put(staticRoot, Shapes.EdgeSE, ToWorld(p), wallCol, Order(p, 5));
                        Put(staticRoot, Shapes.EdgeSW, ToWorld(p), wallCol, Order(p, 5));
                        continue;
                    }
                    var ground = night ? NightGround : DayGround;
                    if (tile == Tile.DogHole) ground = DogHoleCol;
                    Put(staticRoot, Shapes.Diamond, ToWorld(p), ground, Order(p, 0));
                    if (map.CharAt(p) == Village.RatHole) Put(staticRoot, Shapes.Circle, ToWorld(p), HoleCol, Order(p, 1), 0.35f);
                    if (tile == Tile.DogHole) Put(staticRoot, Shapes.Circle, ToWorld(p), new Color(0.1f, 0.08f, 0.06f), Order(p, 1), 0.28f);
                }
        }

        /// <summary>
        /// 가림(깊이 정렬, 기획서 4.2): 지도 그림에서 물체(건물 · 담 · 나무) 픽셀만 발밑 칸의 깊이(x + y)별로 잘라 둔 그림(occ_깊이.png, 위치는 occ.txt의 줄 「깊이 x0 y0 너비 높이」)을
        /// 사람 · 고양이 · 쥐보다 앞에 다시 그린다. 깊이가 d인 물체는 x + y가 d보다 작은 칸(= 물체 뒤쪽)에 선 사람을 가리고, 같거나 큰 칸(= 앞쪽)에 선 사람은 가리지 않는다.
        /// 배경 그림과 같은 픽셀을 덮어 그리므로 아무도 뒤에 없으면 눈에 띄지 않는다. 파일이 없으면 가림 없이 배경만 보인다.
        /// </summary>
        void BuildOccluders(int texW, int texH, bool night)
        {
            var meta = Resources.Load<TextAsset>("Art/occ");
            if (meta == null) return;
            float ppu = MapHalfW * 2f;
            foreach (var line in meta.text.Split('\n'))
            {
                var f = line.Trim().Split(' ');
                if (f.Length != 5) continue;
                int d, x0, y0, w, h;
                if (!int.TryParse(f[0], out d) || !int.TryParse(f[1], out x0) || !int.TryParse(f[2], out y0) || !int.TryParse(f[3], out w) || !int.TryParse(f[4], out h)) continue;
                if (Art.Tex("occ_" + d) == null) continue;
                // 잘라 낸 그림 안에서 칸 (0,0) 가운데(MapU0, MapV0)의 위치 비율. 그림 세로는 위가 y0이고 스프라이트 피벗은 아래가 0이다.
                var sprite = Art.Get("occ_" + d, (MapU0 - x0) / w, 1f - (MapV0 - y0) / h, ppu);
                if (sprite == null) continue;
                var sr = Put(staticRoot, sprite, Vector3.zero, night ? NightMapTint : Color.white, d * 20 - 1);
                sr.transform.localScale = new Vector3(1f, (MapHalfW * 2f) / (MapHalfH * 4f), 1f);
            }
        }

        void Refresh()
        {
            Clear(dynamicRoot);
            glides.Clear();
            glideStart = Time.time;
            if (run == null) return;
            if (NightShown) DrawNight(run.Night);
            else DrawDay(run.DayState);
        }

        bool Controls { get { return mode == Mode.Playing && !run.NightFailed && run.Phase != Phase.Over; } }

        void DrawCandidates(List<Move> moves, Move act, Pos player)
        {
            if (!Controls) return;
            foreach (var m in moves)
            {
                var c = m.Risky ? RiskCol : (m.Kind == MoveKind.Run ? RunCol : WalkCol);
                Put(dynamicRoot, Shapes.DiamondEdge, ToWorld(m.Target), c, Order(m.Target, 3), 0.92f);
                Put(dynamicRoot, Shapes.Diamond, ToWorld(m.Target), new Color(c.r, c.g, c.b, c.a * 0.35f), Order(m.Target, 2), 0.8f);
            }
            var here = act.Kind == MoveKind.Act ? ActCol : (act.Risky ? RiskCol : new Color(1, 1, 1, 0.25f));
            Put(dynamicRoot, Shapes.DiamondEdge, ToWorld(player), here, Order(player, 3), 0.92f);
        }

        /// <summary>시선 띠: 보는 사람에게서 멀어질수록 옅게, 칸마다 바깥쪽 꺾쇠. 진짜 도령은 붉게, 꺾쇠 두 겹(»).</summary>
        void DrawSightBand(Npc n, MapData map, int length, Color col, bool doubleChevron)
        {
            var tiles = n.Sight(map, length);
            float angle = Angle(n.Facing);
            for (int i = 0; i < tiles.Count; i++)
            {
                var p = tiles[i];
                float a = BandAlpha[Mathf.Min(i, BandAlpha.Length - 1)];
                Put(dynamicRoot, Shapes.Diamond, ToWorld(p), new Color(col.r, col.g, col.b, a), Order(p, 2), 0.96f);
                var dir = ScreenVector(n.Facing).normalized;
                var chevCol = new Color(col.r * 0.8f, col.g * 0.6f, col.b * 0.4f, 0.95f);
                var c1 = Put(dynamicRoot, Shapes.Chevron, ToWorld(p) + dir * (doubleChevron ? 0.05f : 0f), chevCol, Order(p, 4), 0.55f);
                c1.transform.rotation = Quaternion.Euler(0, 0, angle);
                if (doubleChevron)
                {
                    var c2 = Put(dynamicRoot, Shapes.Chevron, ToWorld(p) - dir * 0.09f, chevCol, Order(p, 4), 0.55f);
                    c2.transform.rotation = Quaternion.Euler(0, 0, angle);
                }
            }
            // 다음 걸음에 볼 칸: 점선 테두리
            var now = new HashSet<Pos>(tiles);
            foreach (var p in n.NextSight(map, length))
                if (!now.Contains(p))
                    Put(dynamicRoot, Shapes.DiamondDashed, ToWorld(p), new Color(col.r, col.g, col.b, 0.9f), Order(p, 3), 0.94f);
        }

        void DrawDay(DayPhase d)
        {
            var map = d.Map;
            // 임무 칸: 색 마름모 테두리, 끝낸 임무는 붉은 도장
            for (int i = 0; i < d.As.Missions.Length; i++)
                foreach (var p in map.Marks(d.As.Missions[i]))
                {
                    var c = MissionCols[i % MissionCols.Length];
                    if (!d.Done[i])
                    {
                        Put(dynamicRoot, Shapes.Diamond, ToWorld(p), new Color(c.r, c.g, c.b, 0.30f), Order(p, 1), 0.9f);
                        Put(dynamicRoot, Shapes.DiamondEdge, ToWorld(p), new Color(c.r, c.g, c.b, 0.95f), Order(p, 3), 0.96f);
                    }
                    else if (PutIcon("i_stamp", ToWorld(p, 0.06f), 0.42f, Order(p, 8)) == null)
                        Put(dynamicRoot, Shapes.Ring, ToWorld(p, 0.04f), new Color(0.80f, 0.12f, 0.10f, 0.95f), Order(p, 8), 0.46f);
                }

            // 시선: 사람은 분홍, 진짜 도령은 붉게
            foreach (var n in d.Npcs)
            {
                bool real = n.Spec.IsRealLord;
                DrawSightBand(n, map, d.Config.SightLength, real ? RealSightCol : SightCol, real);
            }

            DrawCandidates(d.Candidates(), d.ActHere(), d.Player);

            // 사람들: 물방울 그림자(뾰족한 쪽 = 보는 쪽) + 몸 + 머리 위 다음 걸음 표시
            foreach (var n in d.Npcs)
            {
                var gd = Track(n.Name, n.Pos);
                var shadow = Put(dynamicRoot, Shapes.Droplet, ToWorld(n.Pos), ShadowCol, Order(n.Pos, 9), 0.55f);
                AddGlide(shadow, gd);
                shadow.transform.rotation = Quaternion.Euler(0, 0, Angle(n.Facing));
                Color c = n.Spec.IsRealLord ? LordCol * 0.75f + Color.black * 0.25f : new Color(0.45f, 0.42f, 0.40f);
                c.a = 1f;
                var body = PutChar(NpcArt(n.Spec.Name), n.Facing, ToWorld(n.Pos, -0.02f), Order(n.Pos, 10));
                if (body == null) body = Put(dynamicRoot, Shapes.Circle, ToWorld(n.Pos, 0.28f), c, Order(n.Pos, 10), 0.42f);
                AddGlide(body, gd);
                body.name = n.Name;
                if (n.Spec.IsRealLord)
                    AddGlide(Put(dynamicRoot, Shapes.Ring, ToWorld(n.Pos, 0.02f), RealSightCol, Order(n.Pos, 9), 0.62f), gd);

                DrawNextStep(n, gd);

                // 들켰을 때: 느낌표 말풍선, 진짜 도령이 걷는 나를 보면 점 세 개
                if (d.SawMe.Contains(n))
                {
                    var bubbleAt = ToWorld(n.Pos, 1.15f);
                    bool think = d.LordThinks && n.Spec.IsRealLord;
                    var pic = PutIcon(think ? "i_think" : "i_seen", bubbleAt, 0.42f, Bubble(n.Pos, 14));
                    if (pic != null) { AddGlide(pic, gd); continue; }
                    AddGlide(Put(dynamicRoot, Shapes.Circle, bubbleAt, Color.white, Bubble(n.Pos, 13), 0.36f), gd);
                    if (think)
                        for (int k = -1; k <= 1; k++)
                            AddGlide(Put(dynamicRoot, Shapes.Circle, bubbleAt + new Vector3(0.07f * k, 0, 0), new Color(0.2f, 0.15f, 0.1f), Bubble(n.Pos, 14), 0.06f), gd);
                    else
                    {
                        AddGlide(Put(dynamicRoot, Shapes.Circle, bubbleAt + new Vector3(0, 0.03f, 0), new Color(0.85f, 0.15f, 0.1f), Bubble(n.Pos, 14), 0.07f), gd);
                        AddGlide(Put(dynamicRoot, Shapes.Circle, bubbleAt + new Vector3(0, -0.07f, 0), new Color(0.85f, 0.15f, 0.1f), Bubble(n.Pos, 14), 0.045f), gd);
                    }
                }
            }

            // 나(도령으로 둔갑한 쥐). 달린 걸음에는 네발 모습, 걷거나 기다리면 사람 모습으로 돌아온다.
            bool four = d.FourLegs;
            var pd = Track("나", d.Player);
            var me = PutChar(four ? "lord_run" : "lord", ratFacing, ToWorld(d.Player, -0.02f), Order(d.Player, 13));
            if (me == null)
                me = Put(dynamicRoot, Shapes.Circle, ToWorld(d.Player, four ? 0.18f : 0.30f), LordCol, Order(d.Player, 13), four ? 0.60f : 0.46f);
            AddGlide(me, pd);
            AddGlide(Put(dynamicRoot, Shapes.Ring, ToWorld(d.Player, 0.02f), new Color(1f, 0.95f, 0.5f), Order(d.Player, 12), 0.62f), pd);
            camTarget = ToWorld(d.Player);
        }

        /// <summary>머리 위 다음 걸음 표시(기획서 4.2): 멈춤 = 노란 동그라미, 한 칸 = 화살표 하나, 두 칸 = 화살표 둘. 갈 칸은 노란 테두리. 고양이에게도 쓴다.</summary>
        void DrawNextStep(Npc n, Vector3 gd)
        {
            var yellow = new Color(1f, 0.86f, 0.22f, 1f);
            var head = ToWorld(n.Pos, 0.86f);
            if (n.Planned == 0)
            {
                AddGlide(Put(dynamicRoot, Shapes.Circle, head, yellow, Bubble(n.Pos, 12), 0.2f), gd);
                return;
            }
            var next = n.NextFacing();
            var v = ScreenVector(next).normalized;
            for (int k = 0; k < n.Planned; k++)
            {
                var arrow = Put(dynamicRoot, Shapes.Arrow, head + v * (0.1f + 0.2f * k - 0.1f * (n.Planned - 1)), yellow, Bubble(n.Pos, 12), 0.5f);
                arrow.transform.rotation = Quaternion.Euler(0, 0, Angle(next));
                AddGlide(arrow, gd);
            }
            var to = n.NextPos();
            Put(dynamicRoot, Shapes.DiamondEdge, ToWorld(to), new Color(1f, 0.86f, 0.22f, 0.9f), Order(to, 3), 0.86f);
        }

        static string NpcArt(string name)
        {
            switch (name)
            {
                case "찬모": return "chanmo";
                case "글벗 아이": return "kid";
                case "장꾼": return "peddler";
                case "농부": return "farmer";
                default: return "real";   // 진짜 도령: 꼬리 없는 그림(시트 3B)
            }
        }

        void DrawNight(NightPhase n)
        {
            var map = n.Map;

            // 달빛: 지도는 남색으로만 낮추고 칸마다 어둠을 덮지 않는다. 쥐가 바라보는 앞 3칸(과 제 칸)만 따뜻하게 더 밝다(기획서 4.1).
            var lit = new HashSet<Pos>(Npc.SightLine(map, n.Player, ratFacing, n.Config.SightLength));
            lit.Add(n.Player);
            foreach (var p in lit)
                Put(dynamicRoot, Shapes.Diamond, ToWorld(p), new Color(1f, 0.90f, 0.66f, 0.20f), Order(p, 1), 1.02f);

            // 고양이 눈: 어둠 속에서도 붉게 보인다(자기 칸 포함). 다음 걸음에 닿을 칸은 점선.
            foreach (var p in n.CatCone())
                Put(dynamicRoot, Shapes.Diamond, ToWorld(p), new Color(CatSightCol.r, CatSightCol.g, CatSightCol.b, 0.34f), Order(p, 2), 0.96f);
            DrawCatChevrons(n);
            var coneNow = n.CatCone();
            foreach (var p in n.NextCatCone())
                if (!coneNow.Contains(p))
                    Put(dynamicRoot, Shapes.DiamondDashed, ToWorld(p), new Color(CatSightCol.r, CatSightCol.g, CatSightCol.b, 0.9f), Order(p, 3), 0.94f);

            // 손톱: 늘 같은 칸
            if (!n.Eaten)
            {
                Put(dynamicRoot, Shapes.Diamond, ToWorld(n.NailTile), new Color(1f, 0.95f, 0.6f, 0.35f), Order(n.NailTile, 2), 0.9f);
                if (PutIcon("i_nail", ToWorld(n.NailTile, 0.12f), 0.32f, Order(n.NailTile, 4)) == null)
                    Put(dynamicRoot, Shapes.Circle, ToWorld(n.NailTile, 0.05f), NailCol, Order(n.NailTile, 4), 0.22f);
                Put(dynamicRoot, Shapes.Ring, ToWorld(n.NailTile, 0.05f), ActCol, Order(n.NailTile, 4), 0.34f);
            }

            DrawCandidates(n.Candidates(), n.ActHere(), n.Player);

            // 고양이: 어둠 속에서도 보인다
            var cg = Track("고양이", n.Cat);
            var cs = Put(dynamicRoot, Shapes.Droplet, ToWorld(n.Cat), ShadowCol, Order(n.Cat, 9), 0.5f);
            cs.transform.rotation = Quaternion.Euler(0, 0, Angle(n.CatNpc.Facing));
            AddGlide(cs, cg);
            var catBody = PutChar("cat", n.CatNpc.Facing, ToWorld(n.Cat, -0.02f), Order(n.Cat, 10));
            if (catBody == null)
            {
                catBody = Put(dynamicRoot, Shapes.Circle, ToWorld(n.Cat, 0.25f), CatCol, Order(n.Cat, 10), 0.42f);
                AddGlide(Put(dynamicRoot, Shapes.Circle, ToWorld(n.Cat, 0.42f), CatCol, Order(n.Cat, 11), 0.24f), cg);
            }
            AddGlide(catBody, cg);
            DrawNextStep(n.CatNpc, cg);

            // 쥐(웅크린 모습은 새벽에)
            bool curled = mode == Mode.Dawn;
            var rg = Track("나", n.Player);
            var ratSr = curled
                ? PutArt(dynamicRoot, "rat_curled", 0.5f, 0.06f, ToWorld(n.Player, -0.02f), Color.white, Order(n.Player, 13), 1f, FacesLeft(ratFacing))
                : PutChar("rat", ratFacing, ToWorld(n.Player, -0.02f), Order(n.Player, 13));
            bool ratDrawn = ratSr != null;
            if (!ratDrawn)
                ratSr = Put(dynamicRoot, Shapes.Circle, ToWorld(n.Player, curled ? 0.12f : 0.15f), new Color(0.62f, 0.60f, 0.58f), Order(n.Player, 13), curled ? 0.34f : 0.30f);
            AddGlide(ratSr, rg);
            if (!curled && !ratDrawn)
            {
                var look = Put(dynamicRoot, Shapes.Chevron, ToWorld(n.Player, 0.15f) + ScreenVector(ratFacing).normalized * 0.2f, new Color(0.95f, 0.92f, 0.85f, 0.9f), Order(n.Player, 14), 0.4f);
                look.transform.rotation = Quaternion.Euler(0, 0, Angle(ratFacing));
            }
            camTarget = ToWorld(n.Player);
        }

        void DrawCatChevrons(NightPhase n)
        {
            var tiles = n.CatNpc.Sight(n.Map, n.Config.SightLength);
            float angle = Angle(n.CatNpc.Facing);
            foreach (var p in tiles)
            {
                var c = Put(dynamicRoot, Shapes.Chevron, ToWorld(p), new Color(0.75f, 0.1f, 0.1f, 0.95f), Order(p, 4), 0.55f);
                c.transform.rotation = Quaternion.Euler(0, 0, angle);
            }
        }

        // ───────────────────────── 입력과 카메라

        void Update()
        {
            FitCamera();
            UpdateGlides();

            if (mode == Mode.MissionCut)
            {
                // 약 3초, 탭하면 바로 넘어간다(기획서 6.2)
                float age = Time.time - cutStart;
                if (age >= CutSeconds) FinishMissionCut();
                else if (age > 0.25f && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))) FinishMissionCut();
                return;
            }
            if (mode == Mode.Dawn)
            {
                if (Time.time - dawnStart >= DawnSeconds) FinishDawn();
                return;
            }
            if (mode == Mode.Tutorial)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) BeginPlaying();
                return;
            }
            if (run == null || !Controls) return;

            // 한 번 누른 뒤 0.3초가 지나도록 두 번째가 없으면 1칸 걷기
            if (pendingDir.HasValue && Time.time - pendingTime > DoubleTapSeconds)
            {
                var d = pendingDir.Value;
                pendingDir = null;
                Step(d, false);
                if (!Controls) return;
            }

            if (Input.GetMouseButtonDown(0) && !PointerOverHud(Input.mousePosition))
            {
                Move tapped;
                if (TileTapAt(Input.mousePosition, out tapped))
                {
                    pendingDir = null;
                    Play(tapped);
                    return;
                }
                Dir dir;
                if (QuadrantAt(Input.mousePosition, out dir)) Tap(dir);
            }
            HandleKeys();
        }

        /// <summary>
        /// 칸을 직접 누르는 입력. 길 위 후보 칸(첫째 칸 = 걷기, 둘째 칸 = 달리기)과 내 칸(= 기다리기).
        /// 후보 칸이 아닌 곳은 false를 돌려주어 구역 누르기(한 번 = 걷기, 두 번 = 달리기)로 넘어간다.
        /// </summary>
        bool TileTapAt(Vector3 mouse, out Move move)
        {
            move = default(Move);
            var w = cam.ScreenToWorldPoint(new Vector3(mouse.x, mouse.y, -cam.transform.position.z));
            var moves = run.Phase == Phase.Night ? run.Night.Candidates() : run.DayState.Candidates();
            foreach (var m in moves)
                if (InTile(w, m.Target)) { move = m; return true; }
            var here = PlayerPos();
            if (InTile(w, here))
            {
                move = new Move { Kind = MoveKind.Wait, Target = here, Middle = here };
                return true;
            }
            return false;
        }

        static bool InTile(Vector3 w, Pos p)
        {
            var c = ToWorld(p);
            return Mathf.Abs(w.x - c.x) / 0.5f + Mathf.Abs(w.y - c.y) / 0.25f <= 1f;
        }

        /// <summary>나를 중심으로 가로선·세로선을 그어 화면을 네 구역으로 나눕니다(기획서 1장).</summary>
        bool QuadrantAt(Vector3 mouse, out Dir dir)
        {
            dir = Dir.MinusY;
            var me = cam.WorldToScreenPoint(ToWorld(PlayerPos(), 0.2f));
            float dx = mouse.x - me.x, dy = mouse.y - me.y;
            float dead = 18f * uiScale;
            if (Mathf.Abs(dx) < dead && Mathf.Abs(dy) < dead) return false; // 내 몸은 무시(아래 버튼을 씀)
            if (dx >= 0 && dy >= 0) dir = Dir.MinusY;      // ↗
            else if (dx >= 0) dir = Dir.PlusX;             // ↘
            else if (dy < 0) dir = Dir.PlusY;              // ↙
            else dir = Dir.MinusX;                         // ↖
            return true;
        }

        void Tap(Dir dir)
        {
            if (pendingDir.HasValue && pendingDir.Value == dir && Time.time - pendingTime <= DoubleTapSeconds)
            {
                pendingDir = null;
                Step(dir, true);
                return;
            }
            if (pendingDir.HasValue)
            {
                var first = pendingDir.Value;
                pendingDir = null;
                Step(first, false);
                if (!Controls) return;
            }
            pendingDir = dir;
            pendingTime = Time.time;
        }

        void Step(Dir dir, bool running)
        {
            var moves = run.Phase == Phase.Night ? run.Night.Candidates() : run.DayState.Candidates();
            var want = running ? MoveKind.Run : MoveKind.Walk;
            foreach (var m in moves)
                if (m.Kind == want && m.Dir == dir) { Play(m); return; }
            if (!running && run.Phase == Phase.Day && run.Map.TileAt(PlayerPos() + dir.Step()) == Tile.DogHole)
                Toast("개구멍은 빠르게 두 번 눌러 네 발로 지나요");
            else
                Toast(running ? "그쪽으로는 두 칸을 뛸 수 없어요" : "그쪽은 막혀 있어요");
        }

        void ActOrWait(bool act)
        {
            pendingDir = null;
            if (run.Phase == Phase.Night)
                Play(act ? run.Night.ActHere() : new Move { Kind = MoveKind.Wait, Target = run.Night.Player, Middle = run.Night.Player });
            else
                Play(act ? run.DayState.ActHere() : new Move { Kind = MoveKind.Wait, Target = run.DayState.Player, Middle = run.DayState.Player });
        }

        bool CanAct()
        {
            var m = run.Phase == Phase.Night ? run.Night.ActHere() : run.DayState.ActHere();
            return m.Kind == MoveKind.Act;
        }

        void HandleKeys()
        {
            Dir? dir = null;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.E)) dir = Dir.MinusY;   // ↗
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) dir = Dir.PlusX; // ↘
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.Z)) dir = Dir.PlusY;  // ↙
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Q)) dir = Dir.MinusX; // ↖
            if (Input.GetKeyDown(KeyCode.Space)) { ActOrWait(CanAct()); return; }
            if (!dir.HasValue) return;
            bool runKey = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            pendingDir = null;
            Step(dir.Value, runKey);
        }

        void FitCamera()
        {
            float aspect = Mathf.Max(0.3f, cam.aspect);
            bool close = mode == Mode.Playing || mode == Mode.Dawn || mode == Mode.Tutorial;
            bool whole = zoomOut || !close;
            // 가까이: 주인공을 가운데에 두고 마름모 4칸쯤이 가로에 들어오게(기획서 2.5). 지도: 집 전체.
            float near = Mathf.Max(1.8f, 2.0f / aspect);
            float far = Mathf.Max(4.6f, 3.05f / aspect);
            float size = whole ? far : near;
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, size, 0.2f);
            // 가까이: 주인공(몸 가운데)이 늘 화면 한가운데. 지도 가장자리에서도 따라가고, 지도 밖은 빈 바탕으로 보인다(jin 12-10).
            var target = whole ? new Vector3(0, -4.5f, -10f) : new Vector3(camTarget.x, camTarget.y + 0.3f, -10f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, target, 0.2f);
        }

        bool PointerOverHud(Vector3 mouse)
        {
            var gp = new Vector2(mouse.x / uiScale, (Screen.height - mouse.y) / uiScale);
            foreach (var r in hudRects) if (r.Contains(gp)) return true;
            return false;
        }

        // ───────────────────────── 글자 화면 (OnGUI)

        void Styles()
        {
            if (sBody != null) return;
            sBody = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, richText = true };
            sBody.normal.textColor = new Color(0.12f, 0.1f, 0.08f);
            sSmall = new GUIStyle(sBody) { fontSize = 13 };
            sTitle = new GUIStyle(sBody) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sBig = new GUIStyle(sBody) { fontSize = 19, fontStyle = FontStyle.Bold };
            sButton = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
            sCaption = new GUIStyle(sBody) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sCaption.normal.textColor = Color.white;
            sRule = new GUIStyle(sBody) { fontSize = 23, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            if (font != null) { sBody.font = sSmall.font = sTitle.font = sBig.font = sButton.font = sCaption.font = sRule.font = font; }

            // HUD 그림: 가운데를 늘려 쓰는 9조각(UI 문서 8절). 그림이 없으면 기본 모양.
            var ink = new Color(0.22f, 0.12f, 0.05f);
            sButton = Skin(sButton, "b_norm", "b_press", 16, ink);
            sButtonOff = Skin(new GUIStyle(sButton), "b_dis", "b_dis", 16, new Color(0.35f, 0.32f, 0.30f));
            sButtonReady = Skin(new GUIStyle(sButton), "b_ready", "b_press", 18, ink);
            sBox = Skin(new GUIStyle(), "box", null, 28, ink);
            sPanelDay = Skin(new GUIStyle(), "p_day", null, 22, ink);
            sPanelNight = Skin(new GUIStyle(), "p_night", null, 22, ink);
        }

        static GUIStyle Skin(GUIStyle st, string normal, string active, int border, Color text)
        {
            var n = Art.Tex(normal);
            if (n == null) return st;
            st.normal.background = n; st.hover.background = n; st.focused.background = n;
            var a = active != null ? Art.Tex(active) : null;
            st.active.background = a != null ? a : n;
            st.border = new RectOffset(border, border, border, border);
            st.normal.textColor = st.hover.textColor = st.active.textColor = st.focused.textColor = text;
            st.alignment = TextAnchor.MiddleCenter;
            return st;
        }

        /// <summary>HUD 바탕 그림을 그린다(그림이 없으면 단색).</summary>
        void Skinned(Rect r, GUIStyle st, Color fallback)
        {
            if (st != null && st.normal.background != null) { if (Event.current.type == EventType.Repaint) st.Draw(r, false, false, false, false); }
            else Rct(r, fallback);
        }

        /// <summary>아이콘 그림 한 장(그림이 없으면 아무것도 안 그림).</summary>
        void Icon(Rect r, string name)
        {
            var t = Art.Tex(name);
            if (t != null) GUI.DrawTexture(r, t, ScaleMode.ScaleToFit);
        }

        /// <summary>글 상자(조작 방법, 끝 화면 등): 한지 상자 그림. 투명색을 주면 바탕 없이 자리만 잡는다.</summary>
        Rect Panel(Rect r, Color c)
        {
            hudRects.Add(r);
            if (c.a > 0f) Skinned(r, sBox, c);
            return r;
        }

        void Rct(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }

        void Disc(float cx, float cy, float rx, float ry, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(cx - rx, cy - ry, rx * 2, ry * 2), Shapes.Circle.texture);
            GUI.color = old;
        }

        /// <summary>가운데 (cx, cy)를 기준으로 deg도 기울인 막대.</summary>
        void Bar(float cx, float cy, float len, float thick, float deg, Color c)
        {
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(deg, new Vector2(cx, cy));
            Rct(new Rect(cx - len / 2, cy - thick / 2, len, thick), c);
            GUI.matrix = m;
        }

        /// <summary>게이지: 0~100을 10칸으로(1칸 = 10). 눈 아이콘(의심)과 숫자도 함께.</summary>
        void Gauge(Rect r, float v, float max, Color c, string label)
        {
            int cells = Mathf.Max(1, config.GaugeCells);
            float labelW = 30f;
            if (Art.Tex("i_eye") != null) Icon(new Rect(r.x, r.y - 3, 26, r.height + 6), "i_eye");
            else GUI.Label(new Rect(r.x, r.y - 1, labelW, r.height + 2), label, sSmall);
            float x0 = r.x + labelW, w = r.width - labelW - 30f;
            var empty = Art.Tex("g_empty");
            var full = Art.Tex("g_full");
            if (empty != null && full != null)
            {
                // 게이지 틀 그림(빈 칸 10 / 찬 칸 10)을 의심만큼 잘라 겹친다
                float f = Mathf.Clamp01(v / max);
                var gr = new Rect(x0, r.y, w, r.height);
                GUI.DrawTexture(gr, empty, ScaleMode.StretchToFill);
                if (f > 0) GUI.DrawTextureWithTexCoords(new Rect(gr.x, gr.y, gr.width * f, gr.height), full, new Rect(0, 0, f, 1));
                GUI.Label(new Rect(x0 + w + 4, r.y - 1, 30, r.height + 2), Mathf.RoundToInt(v).ToString(), sSmall);
                return;
            }
            float cw = w / cells;
            float per = max / cells;
            var old = GUI.color;
            for (int i = 0; i < cells; i++)
            {
                var cell = new Rect(x0 + i * cw + 1, r.y + 2, cw - 2, r.height - 4);
                GUI.color = new Color(0, 0, 0, 0.12f); GUI.DrawTexture(cell, white);
                float fill = Mathf.Clamp01((v - i * per) / per);
                if (fill > 0) { GUI.color = c; GUI.DrawTexture(new Rect(cell.x, cell.y, cell.width * fill, cell.height), white); }
            }
            GUI.color = old;
            GUI.Label(new Rect(x0 + w + 4, r.y - 1, 30, r.height + 2), Mathf.RoundToInt(v).ToString(), sSmall);
        }

        void OnGUI()
        {
            Styles();
            hudRects.Clear();
            uiScale = Mathf.Max(1f, Mathf.Min(Screen.width / 400f, Screen.height / 720f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1));
            float W = Screen.width / uiScale, H = Screen.height / uiScale;
            var paper = new Color(0.98f, 0.96f, 0.90f, 0.94f);

            if (mode == Mode.MissionCut) { DrawMissionCut(W, H); return; }

            DrawFade(W, H);

            if (mode == Mode.Tutorial) { DrawTutorial(W, H, paper); return; }

            if (mode == Mode.Title)
            {
                var r = Panel(new Rect(16, H * 0.16f, W - 32, 380), paper);
                GUILayout.BeginArea(new Rect(r.x + 18, r.y + 18, r.width - 36, r.height - 36));
                GUILayout.Label("손톱 먹은 쥐", sTitle);
                GUILayout.Space(22);
                GUILayout.Label(Legend, sRule);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("시작", sButton, GUILayout.Height(48))) StartRun();
                GUILayout.EndArea();
                return;
            }

            if (mode == Mode.Dawn) { DrawDawn(W, H); return; }

            if (mode == Mode.End)
            {
                // 끝 컷을 2.5초 보여 준 뒤 결과 글 상자(기획서 6.2). 그림 파일이 없으면 글 상자만.
                var endTex = Art.Tex(EndArt(run.Ended));
                float endAge = Time.time - endStart;
                if (endTex != null)
                {
                    var oldC = GUI.color;
                    GUI.color = new Color(1, 1, 1, Mathf.Clamp01(endAge / 0.6f));
                    GUI.DrawTexture(new Rect(0, 0, W, H), endTex, ScaleMode.ScaleAndCrop);
                    GUI.color = oldC;
                    if (endAge < EndImageSeconds)
                    {
                        if (Event.current.type == EventType.MouseDown && endAge > 0.6f) endStart = Time.time - EndImageSeconds;
                        return;
                    }
                }
                var r = endTex != null ? Panel(new Rect(16, H - 246, W - 32, 230), paper) : Panel(new Rect(16, H * 0.25f, W - 32, 290), paper);
                GUILayout.BeginArea(new Rect(r.x + 16, r.y + 14, r.width - 32, r.height - 28));
                GUILayout.Label(run.Ended == EndReason.Win ? "임무 완료" : "실패", sTitle);
                GUILayout.Space(6);
                GUILayout.Label(EndText(run.Ended), sBody);
                GUILayout.Label(ResultLine(), sSmall);
                GUILayout.FlexibleSpace();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("다시 하기", sButton, GUILayout.Height(44))) RestartAtNight();
                if (GUILayout.Button("처음 화면", sButton, GUILayout.Height(44))) { mode = Mode.Title; run = null; Clear(dynamicRoot); Clear(staticRoot); }
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
                return;
            }

            if (run.NightFailed)
            {
                var r = Panel(new Rect(16, H * 0.28f, W - 32, 210), paper);
                GUILayout.BeginArea(new Rect(r.x + 16, r.y + 14, r.width - 32, r.height - 28));
                GUILayout.Label(run.Night.Ended == EndReason.CaughtByCat ? "고양이에게 잡혔다" : "해가 떴다", sTitle);
                GUILayout.Space(6);
                GUILayout.Label(EndText(run.Night.Ended) + "\n밤을 처음부터 다시 한다.", sBody);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("다시 하기", sButton, GUILayout.Height(44))) RetryNight();
                GUILayout.EndArea();
                return;
            }

            DrawQuadrantGuide(W, H);
            DrawHud(W, H, paper);
            if (run.Phase == Phase.Day && Time.time < dayHintUntil) DrawDayRule(W, 142f, true);
        }

        void RestartAtNight()
        {
            run.Restart();
            ResetPlayerView();
            zoomOut = false;
            mode = Mode.Playing;
            fadeStart = Time.time; fadeCol = new Color(0.02f, 0.03f, 0.07f);
            BuildStatic();
            Refresh();
            Toast(NightGoal, 3f);
        }

        static string EndArt(EndReason r)
        {
            switch (r)
            {
                case EndReason.Win: return "end_success";
                case EndReason.Suspicion: case EndReason.SeenAsRat: return "end_fail";      // 쥐불놀이
                case EndReason.StepsOut: return "end_stepsout";                              // 그림이 오면 넣는다
                default: return "end_none";
            }
        }

        // ───────────────────────── 조작 설명 팝업 (처음 시작할 때 한 번)

        void DrawTutorial(float W, float H, Color paper)
        {
            Rct(new Rect(0, 0, W, H), new Color(0.02f, 0.03f, 0.07f, 0.55f));   // 뒤의 밤 지도를 살짝 어둡게
            var r = Panel(new Rect(16, H * 0.22f, W - 32, 250), paper);
            GUILayout.BeginArea(new Rect(r.x + 18, r.y + 14, r.width - 36, r.height - 28));
            GUILayout.Label("조작 방법", sTitle);
            GUILayout.Space(6);
            GUILayout.Label("칸을 누르면 걷고, 같은 칸을 빠르게 두 번 누르면 달려요.", sBody);
            GUILayout.Label("붉은 칸은 고양이 눈이에요.", sBody);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("시작", sButton, GUILayout.Height(48))) BeginPlaying();
            GUILayout.EndArea();
        }

        /// <summary>해가 뜨거나 질 때 화면 덮개가 서서히 걷힙니다.</summary>
        void DrawFade(float W, float H)
        {
            float t = (Time.time - fadeStart) / FadeSeconds;
            if (t < 0 || t >= 1) return;
            Rct(new Rect(0, 0, W, H), new Color(fadeCol.r, fadeCol.g, fadeCol.b, 1f - t));
        }

        // ───────────────────────── 새벽 (먹은 뒤 2초)

        void DrawDawn(float W, float H)
        {
            float t = Mathf.Clamp01((Time.time - dawnStart) / DawnSeconds);
            var dawnTex = Art.Tex("dawn");
            if (dawnTex != null)
            {
                // 새벽 그림: 닭이 우는 지붕, 떠오르는 해, 도령 그림자와 웅크린 쥐
                var oldC = GUI.color;
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(t / 0.25f));
                GUI.DrawTexture(new Rect(0, 0, W, H), dawnTex, ScaleMode.ScaleAndCrop);
                GUI.color = oldC;
                if (t > 0.45f) DrawDayRule(W, H * 0.70f, true);
                return;
            }
            Rct(new Rect(0, 0, W, H), new Color(1f, 0.90f, 0.62f, Mathf.Lerp(0f, 0.85f, t)));   // 어둠이 걷힌다
            // 웅크린 쥐
            float cx = W / 2, cy = H * 0.52f;
            var curledTex = Art.Tex("rat_curled");
            if (curledTex != null) GUI.DrawTexture(new Rect(cx - 96, cy - 72, 192, 144), curledTex, ScaleMode.ScaleToFit);
            else
            {
                var grey = new Color(0.62f, 0.60f, 0.58f);
                Disc(cx, cy, 46, 38, grey);
                Disc(cx - 30, cy - 30, 14, 14, grey * 0.9f);
                Disc(cx - 6, cy - 36, 12, 12, grey * 0.9f);
                Bar(cx + 48, cy + 18, 54, 5, -25f, new Color(0.8f, 0.6f, 0.6f));    // 꼬리
            }
            if (t > 0.25f)
            {
                var old = sBig.normal.textColor;
                sBig.normal.textColor = new Color(0.25f, 0.12f, 0.05f);
                sBig.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(0, H * 0.22f, W, 40), "꼬끼오!", sBig);
                sBig.alignment = TextAnchor.UpperLeft;
                sBig.normal.textColor = old;
            }
            if (t > 0.45f) DrawDayRule(W, H * 0.68f, false);
        }

        /// <summary>낮 규칙 두 줄(큰 글자). 새벽 화면 아래, 그리고 낮이 시작된 뒤 몇 초 동안 위쪽에.</summary>
        void DrawDayRule(float W, float y, bool panel)
        {
            var r = new Rect(16, y, W - 32, 76);
            if (panel) Panel(r, new Color(0.98f, 0.96f, 0.90f, 0.95f));
            var old = sRule.normal.textColor;
            sRule.normal.textColor = new Color(0.25f, 0.12f, 0.05f);
            GUI.Label(new Rect(r.x + 14, r.y + 8, r.width - 28, r.height - 16), DayRuleA, sRule);
            sRule.normal.textColor = old;
        }

        // ───────────────────────── 임무 컷 (기획서 6.1)

        void DrawMissionCut(float W, float H)
        {
            var lord = Village.TheLord;
            int i = Mathf.Clamp(cutMission, 0, lord.MissionCuts.Length - 1);
            var cutTex = Art.Tex(lord.MissionCuts[i]);
            if (cutTex != null) GUI.DrawTexture(new Rect(0, 0, W, H), cutTex, ScaleMode.ScaleAndCrop);
            else
            {
                // 그림이 아직 없으면 어두운 바탕에 임무 이름만
                Rct(new Rect(0, 0, W, H), new Color(0.08f, 0.06f, 0.05f, 0.92f));
                var c = MissionCols[i % MissionCols.Length];
                var old = sTitle.normal.textColor;
                sTitle.normal.textColor = new Color(c.r * 0.6f + 0.4f, c.g * 0.6f + 0.4f, c.b * 0.6f + 0.4f);
                GUI.Label(new Rect(0, H * 0.36f, W, 40), lord.MissionNames[i] + " · " + lord.MissionActs[i], sTitle);
                sTitle.normal.textColor = old;
            }

            // 자막 한 줄(글자는 그림에 넣지 않고 게임이 쓴다)
            Rct(new Rect(0, H * 0.84f, W, H * 0.16f), new Color(0, 0, 0, 0.62f));
            GUI.Label(new Rect(16, H * 0.84f, W - 32, H * 0.16f), lord.MissionCaptions[i], sCaption);

            // 남은 시간 줄
            float t = Mathf.Clamp01((Time.time - cutStart) / CutSeconds);
            Rct(new Rect(0, H * 0.84f - 3, W * t, 3), new Color(1f, 0.85f, 0.4f, 0.9f));
        }

        /// <summary>나를 지나는 가로선·세로선을 옅게 그려 네 구역을 보여 줍니다.</summary>
        void DrawQuadrantGuide(float W, float H)
        {
            if (zoomOut) return;
            var me = cam.WorldToScreenPoint(ToWorld(PlayerPos(), 0.2f));
            float gx = me.x / uiScale, gy = (Screen.height - me.y) / uiScale;
            var old = GUI.color;
            GUI.color = run.Phase == Phase.Night ? new Color(1, 1, 1, 0.12f) : new Color(0, 0, 0, 0.10f);
            for (float x = 0; x < W; x += 14) GUI.DrawTexture(new Rect(x, gy, 8, 1.5f), white);
            for (float y = 0; y < H; y += 14) GUI.DrawTexture(new Rect(gx, y, 1.5f, 8), white);
            GUI.color = old;
        }

        void DrawHud(float W, float H, Color paper)
        {
            bool night = run.Phase == Phase.Night;
            var top = new Rect(8, 8, W - 16, night ? 92 : 134);
            hudRects.Add(top);
            Skinned(top, night ? sPanelNight : sPanelDay, night ? new Color(0.08f, 0.09f, 0.16f, 0.85f) : paper);
            float x = top.x + 16, y = top.y + 10, w = top.width - 32;
            // 밤 패널은 먹색이라 글자를 밝게
            Color oldBig = sBig.normal.textColor, oldSmall = sSmall.normal.textColor;
            if (night) { sBig.normal.textColor = new Color(0.98f, 0.93f, 0.80f); sSmall.normal.textColor = new Color(0.92f, 0.88f, 0.78f); }
            if (night)
            {
                var n = run.Night;
                GUI.Label(new Rect(x, y, w, 24), "밤 · 도령의 손톱 찾기" + (run.NightTries > 1 ? " (" + run.NightTries + "번째)" : ""), sBig); y += 28;
                Icon(new Rect(x, y, 20, 20), "i_paw");
                GUI.Label(new Rect(x + 24, y, w * 0.45f, 20), "남은 걸음 <b>" + n.StepsLeft + "</b>/" + n.Config.NightSteps, sSmall);
                Icon(new Rect(x + w * 0.48f, y, 20, 20), "i_catpaw");
                GUI.Label(new Rect(x + w * 0.48f + 24, y, w * 0.52f - 24, 20), "붉은 칸은 고양이 눈", sSmall); y += 22;
                Icon(new Rect(x, y, 20, 20), "i_nail");
                GUI.Label(new Rect(x + 24, y, w - 24, 20), n.CanEat ? "<b>손톱 위다. 「먹기」를 누르세요.</b>" : "빛나는 손톱 칸까지 가서 먹으세요.", sSmall);
            }
            else
            {
                var d = run.DayState;
                GUI.Label(new Rect(x, y, w, 24), "낮 · 도령으로 둔갑", sBig); y += 28;
                Gauge(new Rect(x, y, w, 18), d.Suspicion, d.Config.MaxSuspicion, new Color(0.85f, 0.25f, 0.2f), "의심");
                y += 24;
                Icon(new Rect(x, y, 20, 20), "i_paw");
                GUI.Label(new Rect(x + 24, y, w - 24, 20), "남은 걸음 <b>" + d.StepsLeft + "</b>/" + d.StepLimit + (run.Bonus > 0 ? " (밤 보너스 +" + run.Bonus + ")" : ""), sSmall); y += 22;
                string[] missionIcons = { "i_book", "i_trap", "i_rice" };
                for (int i = 0; i < d.As.Missions.Length; i++)
                {
                    float mx = x + (i % 3) * (w / 3);
                    if (Art.Tex("i_box") != null)
                    {
                        Icon(new Rect(mx, y + 1, 18, 18), d.Done[i] ? "i_boxcheck" : "i_box");
                        Icon(new Rect(mx + 20, y, 22, 20), missionIcons[i % 3]);
                        GUI.Label(new Rect(mx + 44, y, w / 3 - 44, 20), d.As.MissionNames[i], sSmall);
                    }
                    else GUI.Label(new Rect(mx, y, w / 3, 20), (d.Done[i] ? "■ " : "□ ") + d.As.MissionNames[i], sSmall);
                }
            }
            sBig.normal.textColor = oldBig; sSmall.normal.textColor = oldSmall;

            // 화면 아래 버튼: 기다리기는 늘, 먹기 · 임무하기는 그 칸 위에서만(기획서 2.1)
            float bh = 52;
            var bottom = Panel(new Rect(8, H - bh - 16, W - 16, bh + 8), new Color(0, 0, 0, 0));
            bool canAct = CanAct();
            float mapW = bottom.width * 0.26f;
            float left = bottom.width - mapW - 6;
            float aw = left * 0.62f, ww = left - aw - 6;
            string actLabel = night ? run.Night.ActLabel() : run.DayState.ActLabel();
            // 꺼짐(흐린 버튼) / 할 수 있음(노란 테두리 버튼)
            bool actPressed = GUI.Button(new Rect(bottom.x, bottom.y, aw, bh), night ? "먹기" : "임무하기", canAct ? sButtonReady : sButtonOff);
            if (actPressed && canAct) ActOrWait(true);
            if (GUI.Button(new Rect(bottom.x + aw + 6, bottom.y, ww, bh), "기다리기", sButton)) ActOrWait(false);
            if (canAct && !night)
            {
                // 임무 이름은 버튼 위에 작게
                GUI.Label(new Rect(bottom.x, bottom.y - 20, aw, 20), actLabel, sSmall);
            }
            if (GUI.Button(new Rect(bottom.x + bottom.width - mapW, bottom.y, mapW, bh), zoomOut ? "가까이" : "지도", sButton))
                zoomOut = !zoomOut;

            if (myBubble != null && Time.time < myBubbleUntil && !zoomOut)
            {
                // 내 머리 위 말풍선 한 줄
                var me = cam.WorldToScreenPoint(ToWorld(PlayerPos(), 1.1f));
                float bx = me.x / uiScale, by = (Screen.height - me.y) / uiScale;
                var br = new Rect(bx - 90, by - 30, 180, 28);
                Rct(br, new Color(1f, 1f, 1f, 0.95f));
                var bs = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter };
                GUI.Label(br, myBubble, bs);
            }

            if (Time.time < toastUntil && toasts.Count > 0)
            {
                var tr = new Rect(16, H - bh - 30 - 22 * toasts.Count - 20, W - 32, 22 * toasts.Count + 8);
                var old = GUI.color; GUI.color = new Color(0.1f, 0.08f, 0.06f, 0.8f); GUI.DrawTexture(tr, white); GUI.color = old;
                var st = new GUIStyle(sSmall); st.normal.textColor = Color.white;
                for (int i = 0; i < toasts.Count; i++) GUI.Label(new Rect(tr.x + 8, tr.y + 4 + 22 * i, tr.width - 16, 22), toasts[i], st);
            }
        }

        string ResultLine()
        {
            var d = run.DayState;
            if (d == null) return "";
            return "밤 " + run.NightTries + "번째에 성공 · 낮 걸음 " + d.StepsUsed + "/" + d.StepLimit + " · 의심 " + d.Suspicion;
        }

        static string EndText(EndReason r)
        {
            switch (r)
            {
                case EndReason.Win: return "도령으로 둔갑한 쥐는 임무 세 개를 모두 끝내고 쌀을 구했다.";
                case EndReason.Suspicion: return "마을 사람들이 눈치챘다. 의심 100, 쥐불놀이가 되었다.";
                case EndReason.StepsOut: return "임무를 다 못 했는데 해가 졌다. 둔갑이 풀려 버렸다.";
                case EndReason.SeenAsRat: return "진짜 도령이 네 발로 뛰는 나를 보았다. 쥐인 것이 들통났다.";
                case EndReason.CaughtByCat: return "고양이 눈에 들어 잡혔다.";
                case EndReason.Sunrise: return "손톱을 못 먹었는데 해가 떴다.";
                default: return "";
            }
        }
    }
}
