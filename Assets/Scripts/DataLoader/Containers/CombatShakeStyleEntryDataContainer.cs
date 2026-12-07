using System;
using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class CombatShakeStyleEntryDataContainer : CombatShakeStyleEntryDataDictionaryContainer
    {
        private Dictionary<CombatShakeType, CombatShakeStyleEntryData> _combatShakeTypeDict;

        public override void Clear()
        {
            _combatShakeTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _combatShakeTypeDict = new Dictionary<CombatShakeType, CombatShakeStyleEntryData>(count);
        }

        protected override void SubCollectionAdd(int key, CombatShakeStyleEntryData value)
        {
            base.SubCollectionAdd(key, value);
            _combatShakeTypeDict[value.CombatShakeType] = value;
        }

        public float Amount(CombatShakeType combatShakeType, float value)
        {
            if (_combatShakeTypeDict.TryGetValue(combatShakeType, out var entry) == false)
            {
                Log.Error($"[CombatShakeStyleEntryData] 흔들림 세기가 없다: {combatShakeType}");
                return 0f;
            }
            var amount = entry.Base + entry.Gain * value;
            return entry.Max > 0f ? Math.Min(entry.Max, amount) : amount;
        }
    }
}
