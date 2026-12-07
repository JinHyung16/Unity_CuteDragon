using Newtonsoft.Json;
using System.Collections.Generic;

namespace Game.System
{
    public enum HealthBarPositionType
    {
        Follow,
        TopLeft,
        BottomCenter,
    }

    public class GameSettings
    {
        public int Bgm = 70;
        public int Sfx = 80;
        public bool BgmMute = false;
        public bool SfxMute = false;
        public int Fx = 100;
        public bool FxPercentMigrated = false;
        public bool DamageNumbers = true;
        public HealthBarPositionType HealthBarPosition = HealthBarPositionType.Follow;
        public int VibrationStrength = 100;
        [JsonProperty("SkillPositions")]
        public List<SkillHudPosition> SkillPositionList = new List<SkillHudPosition>();
    }

    public class SkillHudPosition
    {
        public CombatSkillType SkillType;
        public float X;
        public float Y;
    }
}
