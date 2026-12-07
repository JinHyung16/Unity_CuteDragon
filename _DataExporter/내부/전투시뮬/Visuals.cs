using System.Collections.Generic;
using System.IO;
using Game.Combat;
using Newtonsoft.Json.Linq;

namespace CuteDragonSim
{
    public static class Visuals
    {
        public static readonly Dictionary<string, float[]> SpriteSizes = new Dictionary<string, float[]>();

        public static string Load(string path)
        {
            if (File.Exists(path) == false)
            {
                return "visuals.json 없음, 적 입 자리와 맞는 모양은 기본값(원 하나)이고 입이 필요한 광선은 안 나간다";
            }
            var root = JObject.Parse(File.ReadAllText(path));
            int mouths = 0, shapes = 0, sprites = 0;
            foreach (var kv in (JObject)root["mouths"])
            {
                EnemyMouths.Set(kv.Key, (float)kv.Value[0], (float)kv.Value[1]);
                mouths++;
            }
            foreach (var kv in (JObject)root["shapes"])
            {
                var arr = kv.Value.ToObject<float[]>();
                EnemyHitShapes.Set(kv.Key, arr);
                shapes++;
            }
            foreach (var kv in (JObject)root["sprites"])
            {
                SpriteSizes[kv.Key] = kv.Value.ToObject<float[]>();
                sprites++;
            }
            return "visuals.json: 입 " + mouths + ", 모양 " + shapes + ", 그림 크기 " + sprites;
        }
    }
}
