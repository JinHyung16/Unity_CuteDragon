using System.Collections.Generic;
using Newtonsoft.Json;

namespace Game.DataLoader
{
    public class WeaponScriptNode
    {
        [JsonProperty("kind")] public string Kind;
        [JsonProperty("time")] public float Time;
        [JsonProperty("args")] public Dictionary<string, object> KeyArgDict;
        [JsonProperty("params")] public Dictionary<string, float> KeyParamDict;
        [JsonProperty("branches")] public List<WeaponScriptBranch> BranchList;

        [JsonProperty("stageNext")] public Dictionary<string, float> KeyStageNextDict;
        [JsonProperty("stageKeepHeading")] public bool StageKeepHeading;
    }

    public class WeaponScriptBranch
    {
        [JsonProperty("condition")] public string Condition;
        [JsonProperty("nodes")] public List<WeaponScriptNode> NodeList;
        [JsonProperty("dst")] public string Dst;
    }

    public class WeaponScriptAction
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("length")] public float Length;
        [JsonProperty("loop")] public bool Loop;
        [JsonProperty("nodes")] public List<WeaponScriptNode> NodeList;
    }

    public class WeaponScriptTransition
    {
        [JsonProperty("src")] public string Src;
        [JsonProperty("branches")] public List<WeaponScriptBranch> BranchList;
    }

    public class WeaponScriptEntry
    {
        [JsonProperty("code")] public string Code;
        [JsonProperty("initial")] public string Initial;
        [JsonProperty("actions")] public List<WeaponScriptAction> ActionList;
        [JsonProperty("transitions")] public List<WeaponScriptTransition> TransitionList;

        private Dictionary<string, WeaponScriptAction> _nameDict;
        private Dictionary<string, WeaponScriptTransition> _srcTransitionDict;

        public WeaponScriptAction Action(string name)
        {
            if (_nameDict == null)
            {
                _nameDict = new Dictionary<string, WeaponScriptAction>(ActionList == null ? 0 : ActionList.Count);
                for(int i = 0; ActionList != null && i < ActionList.Count; ++i)
                {
                    _nameDict[ActionList[i].Name] = ActionList[i];
                }
            }
            return string.IsNullOrEmpty(name) == false && _nameDict.TryGetValue(name, out var a) ? a : null;
        }

        public WeaponScriptTransition Transition(string src)
        {
            if (_srcTransitionDict == null)
            {
                _srcTransitionDict = new Dictionary<string, WeaponScriptTransition>(
                    TransitionList == null ? 0 : TransitionList.Count);
                for(int i = 0; TransitionList != null && i < TransitionList.Count; ++i)
                {
                    _srcTransitionDict[TransitionList[i].Src] = TransitionList[i];
                }
            }
            return string.IsNullOrEmpty(src) == false && _srcTransitionDict.TryGetValue(src, out var t) ? t : null;
        }
    }
}
