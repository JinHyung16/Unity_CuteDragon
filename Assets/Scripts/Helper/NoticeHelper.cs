using Game.Core;
using Game.DataLoader;
using Game.System;

namespace Game.UI
{
    public static class NoticeHelper
    {
        public static bool Menu(LobbyMenuType menuType)
        {
            return Site(LobbyMenuHelper.Get(menuType).SystemUnlockType, menuType);
        }

        public static bool Open(SystemUnlockType unlockType)
        {
            return unlockType == SystemUnlockType.None || SystemUnlockHelper.IsLockShown(unlockType) == false;
        }

        public static bool StageReward()
        {
            return GameManager.Instance.StageRewardMgr.HasPending;
        }

        public static bool DungeonButton()
        {
            return Open(SystemUnlockType.Dungeon) && Dungeon();
        }

        private static bool Site(SystemUnlockType unlockType, LobbyMenuType menuType)
        {
            if (Open(unlockType) == false)
            {
                return false;
            }
            if (SystemUnlockHelper.HasNewAt(unlockType))
            {
                return true;
            }
            switch (menuType)
            {
                case LobbyMenuType.Shop:
                    return Shop();
                case LobbyMenuType.Elpis:
                    return Hero();
                case LobbyMenuType.Headquarters:
                    return MonsterCollection() || GameManager.Instance.ProductionMgr.HasCollectable();
                case LobbyMenuType.Dungeon:
                    return Dungeon();
                case LobbyMenuType.Research:
                    return Trait() || SkillCard() || ElementEnhance();
                case LobbyMenuType.SkillCard:
                    return SkillCard();
                default:
                    return false;
            }
        }

        public static bool Supply()
        {
            if (CurrencyHelper.IsReady() == false || Open(SystemUnlockType.Supply) == false)
            {
                return false;
            }
            var economy = GameManager.Instance.EconomyMgr;
            var goal = economy.IdleGoldPerSecond() * GameRoot.Instance.IdleRewardConfigDataContainer.Data.SupplyNoticeSeconds;
            var pending = economy.PendingGold;
            return pending >= 1d && pending >= goal;
        }

        public static bool Shop()
        {
            return ShopCategory(ShopCategoryType.Gacha) || ShopCategory(ShopCategoryType.CurrencyPack)
                || ShopCategory(ShopCategoryType.Package);
        }

        public static bool ShopCategory(ShopCategoryType category)
        {
            switch (category)
            {
                case ShopCategoryType.Gacha:
                    return ShopGachaFree();
                case ShopCategoryType.CurrencyPack:
                    return ShopCurrencyFree();
                default:
                    return ShopPackageFree();
            }
        }

        public static bool ShopGachaFree()
        {
            var rows = GameRoot.Instance.ShopGachaDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                var ticket = rows[i].ShopGachaType == ShopGachaType.Elpis && GameManager.Instance.ElpisMgr.UsesFreeRecruit(1);
                if ((ticket || ShopGacha.IsFreeReady(rows[i].ShopGachaType)) && SystemUnlockHelper.IsUnlocked(rows[i].SystemUnlockType))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ShopCurrencyFree()
        {
            var packs = ShopHelper.GetCurrencyPacks();
            for(int i = 0; i < packs.Count; ++i)
            {
                if (ShopHelper.IsCurrencyPackHidden(packs[i]))
                {
                    continue;
                }
                var ids = packs[i].CurrencyProductIdArray;
                for(int p = 0; p < ids.Length; ++p)
                {
                    if (Product(PurchaseKindType.CurrencyProduct, ids[p]))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool ShopPackageFree()
        {
            var packages = ShopHelper.GetPackages();
            for(int i = 0; i < packages.Count; ++i)
            {
                if (Product(PurchaseKindType.Package, packages[i].Id))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool Product(PurchaseKindType kind, int id)
        {
            var order = ShopHelper.GetOrder(kind, id);
            return order != null && order.IsFreeReady;
        }

        public static bool Hero()
        {
            var elpisList = GameManager.Instance.ElpisMgr;
            if (elpisList.HasNew || elpisList.HasPending || ElpisRecruit())
            {
                return true;
            }
            var list = ElpisHelper.GetElpisDataList();
            for(int i = 0; i < list.Count; ++i)
            {
                if (Elpis(list[i].Id))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool ElpisRecruit()
        {
            return Open(SystemUnlockType.ElpisRecruit)
                && (ElpisHelper.UsesFreeRecruit(1) || ShopGacha.IsFreeReady(ShopGachaType.Elpis));
        }

        public static bool Elpis(int id)
        {
            var elpisMgr = GameManager.Instance.ElpisMgr;
            if (elpisMgr.IsPending(id))
            {
                return true;
            }
            if (elpisMgr.IsOwned(id) == false)
            {
                return false;
            }
            return ElpisHelper.CanStarUp(id) || elpisMgr.HasUnreadBond(id) || ElpisHelper.CanLevelUp(id) || WeaponUpgradable(id) || (id == elpisMgr.EquippedId && EquipmentUpgradable());
        }

        public static bool WeaponUpgradable(int elpisId)
        {
            return Open(SystemUnlockType.ExclusiveWeapon)
                && ExclusiveWeapons.Of(elpisId) != null
                && SkillCardLevelUp(ExclusiveWeapons.SkillOf(elpisId));
        }

        public static bool EquipmentUpgradable()
        {
            if (Open(SystemUnlockType.Equipment) == false)
            {
                return false;
            }
            var equipment = GameManager.Instance.EquipmentMgr;
            var parts = EquipmentHelper.PartList;
            for(int i = 0; i < parts.Count; ++i)
            {
                if (equipment.CanUpgrade(parts[i]) == EquipmentResultType.Upgraded)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool Trait()
        {
            return Open(SystemUnlockType.Research) && BloodlineHelper.CanAwaken();
        }

        public static bool ElementEnhance()
        {
            if (Open(SystemUnlockType.ElementEnhance) == false)
            {
                return false;
            }
            var rows = GameRoot.Instance.ElementEnhanceDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (ElementEnhanceable(rows[i].ElementType))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool ElementEnhanceable(ElementType elementType)
        {
            var gm = GameManager.Instance;
            return Open(SystemUnlockType.ElementEnhance)
                && gm.ElementEnhanceMgr.IsMaxed(elementType) == false
                && gm.EconomyMgr.Amount(EconomyManager.ClawShardOf(elementType)) >= gm.ElementEnhanceMgr.Cost(elementType)
                && gm.EconomyMgr.Gold >= gm.ElementEnhanceMgr.GoldCost(elementType);
        }

        public static bool Dungeon()
        {
            var list = DungeonHelper.SortedByOrder();
            for(int i = 0; i < list.Count; ++i)
            {
                if (DungeonRow(list[i]))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool DungeonRow(DungeonData row)
        {
            return Open(row.SystemUnlockType)
                && DungeonHelper.Bookmarks(row.DungeonType) >= DungeonHelper.EntryCost(row.DungeonType);
        }

        public static bool MonsterCollection()
        {
            return Open(SystemUnlockType.MonsterCollection) && MonsterCollectionHelper.HasNotice();
        }

        public static bool DifficultySelect()
        {
            return Open(SystemUnlockType.DifficultySelect) && SystemUnlockHelper.HasNewAt(SystemUnlockType.DifficultySelect);
        }

        public static bool Mission()
        {
            return Open(SystemUnlockType.MissionPanel) && MissionHelper.HasNotice();
        }

        public static bool Equipment(bool upgradable)
        {
            return upgradable && Open(SystemUnlockType.Equipment);
        }

        public static bool SkillCardLevelUp(AugmentKindType kindType)
        {
            return GameManager.Instance.SkillCardMgr.CanLevelUp(kindType);
        }

        public static bool SkillCard()
        {
            if (Open(SystemUnlockType.Skill) == false)
            {
                return false;
            }
            var cards = GameManager.Instance.SkillCardMgr;
            if (cards.HasNew || cards.HasPending)
            {
                return true;
            }
            var all = GameRoot.Instance.AugmentDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                if (all[i].AugmentType == AugmentType.Skill && SkillCardLevelUp(all[i].AugmentKindType))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
