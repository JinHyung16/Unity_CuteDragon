using System.Collections.Generic;
using Game.ActionScript;
using Game.Utility;

namespace Game.Combat
{
    public static class MoveMotionBuilder
    {
        private static Dictionary<string, MoveTag> _fieldDict;

        public static void Overlay(ref MoveMotion m, Dictionary<string, float> over)
        {
            var index = Index();
            foreach (var pair in over)
            {
                MoveTag tag;
                if (index.TryGetValue(pair.Key, out tag) == false)
                {
                    Log.Error("[MoveMotionBuilder] 런타임이 모르는 항이다: " + pair.Key);
                    continue;
                }
                tag.Overlay(ref m, pair.Key, pair.Value);
            }
        }

        public static void Warm()
        {
            Index();
        }

        private static Dictionary<string, MoveTag> Index()
        {
            if (_fieldDict != null)
            {
                return _fieldDict;
            }
            _fieldDict = new Dictionary<string, MoveTag>(64);
            foreach (var definition in TagRegistry.TagsOf("move"))
            {
                var tag = definition as MoveTag;
                if (tag == null)
                {
                    continue;
                }
                var args = tag.ArgArray;
                for(int i = 0; args != null && i < args.Length; ++i)
                {
                    Bind(args[i].Field, tag);
                }
                var extra = tag.ExtraFieldArray;
                for(int i = 0; extra != null && i < extra.Length; ++i)
                {
                    Bind(extra[i], tag);
                }
            }
            return _fieldDict;
        }

        private static void Bind(string field, MoveTag tag)
        {
            if (string.IsNullOrEmpty(field))
            {
                return;
            }
            MoveTag owner;
            if (_fieldDict.TryGetValue(field, out owner))
            {
                Log.Error("[MoveMotionBuilder] " + field + " 를 두 태그가 든다: "
                    + owner.Name + " · " + tag.Name);
                return;
            }
            _fieldDict.Add(field, tag);
        }
    }
}
