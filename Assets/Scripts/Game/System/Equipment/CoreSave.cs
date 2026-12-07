using Newtonsoft.Json;
using System.Collections.Generic;

namespace Game.System
{
    public class CoreSave
    {
        public int Id;
        public EquipmentPartType Part;
        public CoreGradeType Grade;
        [JsonProperty("Options")]
        public List<int> OptionList = new List<int>(3);
        [JsonProperty("SubOptions")]
        public List<int> SubOptionList = new List<int>(3);
        [JsonProperty("SubValues")]
        public List<float> SubValueList = new List<float>(3);
        public CoreSetType Set;
        [JsonProperty("SetOptions")]
        public List<int> SetOptionList = new List<int>(2);
        public AugmentKindType Skill;
        public bool Locked;
        public int Socket;
    }

    public class LegacyGemSave
    {
        public EquipmentPartType Part;
        public CoreGradeType Grade;
        public bool Locked;
        public int Socket;
    }
}
