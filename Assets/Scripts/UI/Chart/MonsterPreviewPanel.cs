using System.Collections.Generic;
using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class MonsterPreviewPanel : BaseComponent
    {
        [SerializeField] private StageEnemyStrip _strip;
        [SerializeField] private RectTransform _cardRoot;

        private readonly List<MonsterCollectionEntry> _entryList = new List<MonsterCollectionEntry>(8);
        private readonly List<MonsterCardComponent> _cardList = new List<MonsterCardComponent>(8);

        public void SetStage(int stage)
        {
            Clear();
            _strip.SetStage(stage);
            StageInfoHelper.BuildMonsters(stage, _entryList);
            for(int i = 0; i < _entryList.Count; ++i)
            {
                var card = MonsterCardComponent.Auto.CreateForUI(_cardRoot);
                card.SetData(_entryList[i]);
                _cardList.Add(card);
            }
        }

        public void Clear()
        {
            for(int i = 0; i < _cardList.Count; ++i)
            {
                MonsterCardComponent.Auto.Release(_cardList[i]);
            }
            _cardList.Clear();
        }
    }
}
