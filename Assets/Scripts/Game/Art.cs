using System.Collections.Generic;
using UnityEngine;

namespace SonTob.Game
{
    /// <summary>
    /// Resources/Art의 그림 파일을 스프라이트로 바꿔 줍니다.
    /// 지도(map_day)와 컷은 jin의 그림, 캐릭터 · 손톱은 tools/make_art.py가 그린다.
    /// 파일이 없으면 null을 돌려주고, 부르는 쪽이 도형 그림으로 대신합니다.
    /// 캐릭터는 1유닛 = 64픽셀(칸 하나가 64 × 32)이고, 지도 그림은 자기 칸 크기에 맞춘 값을 따로 준다.
    /// </summary>
    public static class Art
    {
        const float PixelsPerUnit = 64f;
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        public static Texture2D Tex(string name)
        {
            Texture2D t;
            if (!textures.TryGetValue(name, out t))
            {
                t = Resources.Load<Texture2D>("Art/" + name);
                textures[name] = t;
            }
            return t;
        }

        /// <summary>pivotX · pivotY는 그림 안의 비율(0~1, 왼쪽 아래가 0). 발 밑에 놓으려면 (0.5, 0.08).</summary>
        public static Sprite Get(string name, float pivotX = 0.5f, float pivotY = 0.5f, float pixelsPerUnit = PixelsPerUnit)
        {
            string key = name + "|" + pivotX + "|" + pivotY + "|" + pixelsPerUnit;
            Sprite s;
            if (sprites.TryGetValue(key, out s)) return s;
            var t = Tex(name);
            if (t != null)
            {
                s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(pivotX, pivotY), pixelsPerUnit);
                s.name = name;
            }
            sprites[key] = s;
            return s;
        }
    }
}
