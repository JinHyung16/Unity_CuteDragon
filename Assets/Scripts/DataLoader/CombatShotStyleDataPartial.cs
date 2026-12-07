using Game.Core;
using System;
using UnityEngine;

namespace Game.DataLoader
{
    public partial class CombatShotStyleData
    {

        private Sprite _boltCache;

        public Sprite BoltSprite
        {
            get
            {
                if (_boltCache == null)
                {
                    _boltCache = SpriteLoaders.Instance.Get(BoltSpritePath);
                }
                return _boltCache;
            }
        }
    }
}
