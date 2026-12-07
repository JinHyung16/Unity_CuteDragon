import json
import math
import os
import sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Assets", "GameData")
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "골드경제.tsv")
MAX_DAYS = 600


def load(name):
    with open(os.path.join(ROOT, name + ".json"), encoding="utf-8") as f:
        data = json.load(f)
    return data if isinstance(data, list) else list(data.values())[0]


def one(name):
    return load(name)[0]


STAGES = {r["Id"]: r for r in load("StageData")}
ZONES = load("ZoneData")
DIFF = sorted(load("DifficultyData"), key=lambda r: r["Id"])
REWARD = one("StageRewardConfigData")
IDLE = one("IdleRewardConfigData")
WING = one("WingConfigData")
ACCOUNT = one("AccountConfigData")
POWER = one("CombatPowerConfigData")
ELPIS = one("ElpisStatConfigData")
EQUIP_CFG = one("EquipmentConfigData")
EQUIP = load("EquipmentData")
GROWTH = {r["Id"]: r for r in load("GrowthLevelData")}
STAR = {r["Id"]: r for r in load("GrowthStarData")}
STAR_COST = {r["Star"]: r for r in load("ElpisStarCostData")}
SKILL_LEVEL = {r["Id"]: r for r in load("SkillLevelData")}
BLOOD_ATTACK = next(r for r in load("BloodlineData") if r["BloodlineType"] == "Attack")
BLOOD_HEALTH = next(r for r in load("BloodlineData") if r["BloodlineType"] == "Health")
BLOOD_CRIT_RATE = next(r for r in load("BloodlineData") if r["BloodlineType"] == "CriticalChance")
BLOOD_CRIT_DAMAGE = next(r for r in load("BloodlineData") if r["BloodlineType"] == "CriticalDamage")
BLOOD_CFG = one("BloodlineConfigData")
TIERS = sorted(load("BloodlineTierData"), key=lambda r: r["Tier"])
HQ = {r["CurrencyType"]: r for r in load("HeadquartersProductionData")}
DUNGEON = one("DungeonConfigData")
DUNGEON_TIER = {}
for r in load("DungeonRewardTierData"):
    DUNGEON_TIER.setdefault(r["DungeonType"], []).append(r)
DUNGEON_RULE = {r["DungeonType"]: r for r in load("DungeonRuleData")}
CLAW_TIER = sorted(load("ElementEnhanceTierData"), key=lambda r: r["Tier"])
MAIN_ELEMENT_RUNS_PER_WEEK = 4
MISSION_BOX = {(r["MissionCategoryType"], r["Point"]): r for r in load("MissionPointRewardData")}
ATTEND = {r["Day"]: r for r in load("AttendanceData")}
UNLOCK = {r["SystemUnlockType"]: r["UnlockCondition"] for r in load("SystemUnlockData")}
PHASES = {}
for r in load("StagePhaseData"):
    PHASES.setdefault(r["StageId"], []).append(r)
PHASE_TYPE = {r["NodeType"]: r for r in load("StagePhaseTypeData")}
WEIGHTS = {}
for r in load("StagePhaseEnemyWeightData"):
    WEIGHTS.setdefault(r["StagePhaseId"], []).append(r)
CHARGE = {r["StageId"]: r for r in load("StageChargeWaveData")}
COIN = next(r for r in load("PickupData") if r["PickupType"] == "Coin")
CHARGE_CFG = one("ChargeEnemyConfigData")
ENEMY_STAT = {r["EnemyType"]: r for r in load("EnemyStatData")}
ENEMY = {r["EnemyType"]: r for r in load("EnemyData")}
PURIFY = sorted(load("PurifyScoreTierData"), key=lambda r: r["MinRate"])
WIN_PURIFY_MULT = next(r["RewardMultiplier"] for r in PURIFY if r["MinRate"] >= 0.7)
CLEAR_BONUS_BASE = 60.0
CLEAR_BONUS_PER_STAGE = 40.0

GOLD_ID = 1
BLOOD_GAIN_SPAN = 5
GREEDY_LAST_STAGE = 150
SAVE_TOLERANCE = 1.5


def unlock_stage(system):
    cond = UNLOCK.get(system) or ""
    digits = "".join(c for c in cond if c.isdigit())
    return int(digits) if digits else 0


def zone_of(stage):
    for z in ZONES:
        if z["StageNumberFrom"] <= stage <= z["StageNumberTo"]:
            return z
    return ZONES[-1]


def recommended(diff, stage):
    first = STAGES[1]["RecommendedCombatPower"]
    d = DIFF[diff]
    return first * d["HpMultiplier"] * math.pow(STAGES[stage]["RecommendedCombatPower"] / first, d["StageScalingPower"])


def easy_mult(diff, stage):
    return zone_of(stage).get("EasyGoldMultiplier", 1) if diff == 0 else 1


def reward_mult(diff):
    return 1 if diff == 0 else REWARD["UpperModeMultiplier"]


def first_clear_gold(diff, stage):
    m = reward_mult(diff)
    zone = zone_of(stage)
    chapter = zone["ChapterNumber"]
    gold = REWARD["FirstMilestoneGoldPerStage"] * stage * m + REWARD["SecondMilestoneGoldPerStage"] * stage * m
    if stage == zone["StageNumberTo"]:
        gold += REWARD["EndClearGoldPerChapter"] * chapter * m
    elif stage == zone["StageNumberFrom"] + 4:
        gold += REWARD["MiddleClearGoldPerChapter"] * chapter * m
    return gold * easy_mult(diff, stage)


def enemy_gold(enemy_type):
    return ENEMY_STAT[ENEMY[enemy_type]["StatEnemyType"]]["Gold"]


def kill_gold(stage):
    total = 0.0
    for p in PHASES[stage]:
        kind = p["PhaseType"]
        if kind == "Meteor":
            total += REWARD["MeteorBonusGoldBase"] + REWARD["MeteorBonusGoldPerStage"] * stage
        elif kind == "Charge":
            total += CHARGE[stage]["Count"] * enemy_gold("ChargeDragon") * CHARGE_CFG["GoldMultiplier"]
        elif kind == "Legion":
            total += enemy_gold("LegionBoss")
        else:
            rows = WEIGHTS.get(p["Id"], [])
            weight = sum(r["Weight"] for r in rows)
            mean = sum(enemy_gold(r["EnemyType"]) * r["Weight"] for r in rows) / weight if weight else 0
            total += p["Size"] * mean + (p["DivisionBossCount"] + PHASE_TYPE[kind]["EliteCount"]) * enemy_gold("Boss")
    return total


def coin_gold(stage, mult):
    count = sum(p["Size"] for p in PHASES[stage] if p["PhaseType"] not in ("Meteor", "Charge", "Legion"))
    return count * COIN["DropRate"] * max(1, round((COIN["Value"] + COIN["ValuePerStage"] * stage) * mult))


def run_gold(diff, stage):
    mult = DIFF[diff]["GoldMultiplier"]
    kills = kill_gold(stage) * mult * REWARD["KillGoldScale"] + coin_gold(stage, mult)
    bonus = round((CLEAR_BONUS_BASE + CLEAR_BONUS_PER_STAGE * stage) * mult)
    return round((kills + bonus) * WIN_PURIFY_MULT * easy_mult(diff, stage))


def idle_gold_per_hour(diff, stage):
    return STAGES[stage]["StandardGold"] * DIFF[diff]["GoldMultiplier"] * IDLE["IdleGoldRatio"] * easy_mult(diff, stage)


def reward_gold_scale(acc):
    reference = REWARD.get("RewardGoldReference", 0)
    if reference <= 0:
        return 1
    best = max(STAGES[max(1, acc.cleared_by[d])]["StandardGold"] * DIFF[d]["GoldMultiplier"] * easy_mult(d, max(1, acc.cleared_by[d])) for d in range(3) if d == 0 or acc.cleared_by[d] > 0)
    return max(1, best / reference)


def mission_gold(cat, point):
    total = 0
    for (c, p), r in MISSION_BOX.items():
        if c == cat and p <= point and r["RewardCurrencyIds"] == [GOLD_ID]:
            total += r["RewardAmounts"][0]
    return total


def attendance_gold(day):
    r = ATTEND[(day - 1) % 7 + 1]
    return r["RewardAmounts"][0] if r["RewardCurrencyIds"] == [GOLD_ID] else 0


BASE_ATTACK = ELPIS["BaseFirepower"] * ELPIS["DamagePerFirepower"] / ELPIS["BaseShotsPerSecond"]
BASE_HP = ELPIS["BaseMaxHp"]
ATTACK_CP = POWER["AttackWeight"] + ELPIS["BaseCriticalChance"] * POWER["CriticalRateWeight"] + ELPIS["BaseCriticalDamage"] * POWER["CriticalDamageWeight"]
HP_CP = POWER["HealthWeight"]
RATIO_END = {0: (6, 2, 2), 1: (4, 1, 5), 2: (2.5, 0.5, 7)}
RATIO_START = {0: (10, 0, 0), 1: (6, 2, 2), 2: (4, 1, 5)}

PLAYERS = {
    "적게": dict(runs=(2, 3), idle_claims=1, sweep_ad=0, sweep_wing=0, ads=False, daily_point=20, weekly_point=20, session_min=15),
    "보통": dict(runs=(5, 6), idle_claims=2, sweep_ad=2, sweep_wing=0, ads=False, daily_point=60, weekly_point=80, session_min=30),
    "많이": dict(runs=(15, 15), idle_claims=3, sweep_ad=2, sweep_wing=3, ads=True, daily_point=100, weekly_point=100, session_min=90),
}


def blood_sum(row, level):
    return row["BaseValue"] * (math.pow(row["ValueGrowth"], level) - 1) / (row["ValueGrowth"] - 1)


class Account:
    def __init__(self):
        self.gold = 0.0
        self.level = 1
        self.stars = 0
        self.blood = 0
        self.equip = [1] * len(EQUIP)
        self.skill = 1
        self.diff = 0
        self.cleared = 0
        self.cleared_by = [0, 0, 0]
        self.built = set()
        self.wings = WING["WingStartMax"]
        self.account_level = 1
        self.account_exp = 0
        self.dungeon_open_day = 0
        self.greedy = False
        self.tickets_in = 0.0
        self.tickets_used = [0] * len(EQUIP)
        self.claw = 0.0
        self.claw_level = 0

    def elpis_mult(self, level=None, stars=None):
        level = self.level if level is None else level
        stars = self.stars if stars is None else stars
        return (1 + GROWTH[level]["Bonus"]) * (1 + STAR[stars]["Bonus"])

    def cp_with(self, level=None, stars=None, blood=None, equip=None):
        blood = self.blood if blood is None else blood
        equip = self.equip if equip is None else equip
        mult = self.elpis_mult(level, stars)
        blood_attack, blood_hp = self.blood_stats(blood)
        crit_rate, crit_damage = self.blood_crit(blood)
        equip_attack, equip_hp, equip_crit, equip_heal = self.equip_stats(equip)
        attack = BASE_ATTACK * mult + blood_attack + equip_attack
        hp = BASE_HP * mult + blood_hp + equip_hp
        rate = ELPIS["BaseCriticalChance"] + crit_rate
        damage = ELPIS["BaseCriticalDamage"] + crit_damage + equip_crit
        return (attack * (POWER["AttackWeight"] + rate * POWER["CriticalRateWeight"] + damage * POWER["CriticalDamageWeight"])
                + hp * (POWER["HealthWeight"] + equip_heal * POWER["HealWeight"]))

    def base_equip(self):
        return [1] * len(EQUIP)

    def elpis_cp(self):
        return self.cp_with(blood=0, equip=self.base_equip())

    def blood_levels(self, n):
        common = BLOOD_CFG["NormalCommonRate"]
        return min(n * common / 2, BLOOD_ATTACK["MaxLevel"]), min(n * common / 2, BLOOD_HEALTH["MaxLevel"])

    def blood_stats(self, n=None):
        a, h = self.blood_levels(self.blood if n is None else n)
        return blood_sum(BLOOD_ATTACK, a), blood_sum(BLOOD_HEALTH, h)

    def blood_crit(self, n=None):
        n = self.blood if n is None else n
        return [blood_sum(row, min(n * BLOOD_CFG["NormalUncommonRate"] / 2, row["MaxLevel"])) for row in (BLOOD_CRIT_RATE, BLOOD_CRIT_DAMAGE)]

    def blood_cp_at(self, n):
        return self.cp_with(blood=n, equip=self.base_equip()) - self.cp_with(blood=0, equip=self.base_equip())

    def blood_cp(self):
        return self.blood_cp_at(self.blood)

    def blood_cost(self):
        if self.blood == 0 and "FirstAwakenCost" in BLOOD_CFG:
            return BLOOD_CFG["FirstAwakenCost"]
        return round(BLOOD_CFG["AwakenBaseCost"] * math.pow(BLOOD_CFG["AwakenCostGrowth"], self.blood))

    def blood_gain(self):
        return (self.cp_with(blood=self.blood + BLOOD_GAIN_SPAN) - self.cp()) / BLOOD_GAIN_SPAN

    def equip_stat(self, part, level, kind):
        row = EQUIP[part]
        base = row["StatBase"] if kind == 0 else row["SubStatBase"]
        growth = row["StatGrowth"] if kind == 0 else row["SubStatGrowth"]
        if base == 0:
            return 0.0
        if growth == 1:
            return base * (level - 1)
        return base * (1 - math.pow(growth, level - 1)) / (1 - growth)

    def equip_stats(self, levels):
        attack = 0.0
        hp = 0.0
        crit = 0.0
        heal = 0.0
        for part, row in enumerate(EQUIP):
            for kind, stat in ((0, row["ElpisStatType"]), (1, row["SubElpisStatType"])):
                v = self.equip_stat(part, levels[part], kind)
                if stat == "Attack":
                    attack += v
                elif stat == "Health":
                    hp += v
                elif stat == "CriticalDamage":
                    crit += v
                elif stat == "HealAmount":
                    heal += v
        return attack, hp, crit, heal

    def equip_cp_of(self, levels):
        return self.cp_with(equip=levels) - self.cp_with(equip=self.base_equip())

    def equip_cp(self):
        return self.equip_cp_of(self.equip)

    def ticket_cost(self, part):
        row = EQUIP[part]
        return round(row["TicketBase"] * math.pow(row["TicketGrowth"], self.equip[part] - 1))

    def tickets_left(self, part):
        return self.tickets_in / len(EQUIP) - self.tickets_used[part]

    def equip_cost(self, part):
        row = EQUIP[part]
        return round(row["GoldBase"] * math.pow(row["GoldGrowth"], self.equip[part] - 1))

    def cp(self):
        return self.cp_with()


def targets(acc, stage, mix=False):
    rec = recommended(acc.diff, stage)
    if acc.greedy and not mix:
        return float("inf"), [float("inf")] * 3
    t = (stage - 1) / 149
    s = RATIO_START[acc.diff]
    e = RATIO_END[acc.diff]
    ratio = [(s[i] + (e[i] - s[i]) * t) / 10 for i in range(3)]
    if stage < unlock_stage("Bloodline") and acc.diff == 0:
        ratio = [1, 0, 0]
    elif stage < unlock_stage("Equipment") and acc.diff == 0:
        ratio = [ratio[0] + ratio[2], ratio[1], 0]
    return rec, [rec * r for r in ratio]


def grow(acc, stage, spend):
    rec, want = targets(acc, stage)
    cap = DIFF[acc.diff]["ElpisMaxLevel"]
    while True:
        options = []
        if acc.elpis_cp() < want[0] or acc.cp() < rec:
            if acc.level < cap:
                cost = GROWTH[acc.level]["Cost"]
                gain = acc.cp_with(level=acc.level + 1) - acc.cp()
                options.append((cost / max(gain, 1e-9), cost, "elpis_level"))
            if acc.stars < 5:
                cost = STAR_COST[acc.stars + 1]["GoldCost"]
                gain = acc.cp_with(stars=acc.stars + 1) - acc.cp()
                options.append((cost / max(gain, 1e-9), cost, "elpis_star"))
        if (acc.blood_cp() < want[1] or acc.cp() < rec) and acc.cleared_by[0] >= unlock_stage("Bloodline"):
            cost = acc.blood_cost()
            options.append((cost / max(acc.blood_gain(), 1e-9), cost, "bloodline"))
        if acc.cleared_by[0] >= unlock_stage("Equipment"):
            for part in range(len(EQUIP)):
                if acc.equip[part] < EQUIP_CFG["MaxLevel"] and acc.tickets_left(part) >= acc.ticket_cost(part):
                    levels = list(acc.equip)
                    levels[part] += 1
                    gain = acc.equip_cp_of(levels) - acc.equip_cp()
                    cost = acc.equip_cost(part)
                    options.append((cost / max(gain, 1e-9), cost, "equipment", part))
        if not options:
            return
        options = [o for o in options if o[2] != "elpis_star" or acc.elpis_cp() < want[0] or acc.cp() < rec]
        options.sort()
        if acc.greedy:
            near = [o for o in options if o[1] <= acc.gold and o[0] <= options[0][0] * SAVE_TOLERANCE]
            options = near or options
        best = options[0]
        if best[1] > acc.gold:
            return
        acc.gold -= best[1]
        spend[best[2]] = spend.get(best[2], 0) + best[1]
        if best[2] == "elpis_level":
            acc.level += 1
        elif best[2] == "elpis_star":
            acc.stars += 1
        elif best[2] == "bloodline":
            acc.blood += 1
            tier_index = acc.blood // TIERS[0]["LevelCount"]
            if acc.blood % TIERS[0]["LevelCount"] == 0 and tier_index <= len(TIERS):
                tier = TIERS[tier_index - 1]
                if tier["RewardItemType"] == "Gold":
                    acc.gold += tier["RewardAmount"]
                    spend["gen_bloodline_tier"] = spend.get("gen_bloodline_tier", 0) + tier["RewardAmount"]
        else:
            acc.tickets_used[best[3]] += acc.ticket_cost(best[3])
            acc.equip[best[3]] += 1


def side_sinks(acc, spend):
    total_cleared = acc.cleared_by[0] + acc.cleared_by[1] + acc.cleared_by[2]
    while acc.cleared_by[0] >= unlock_stage("ElementEnhance"):
        tier = claw_tier(acc.claw_level)
        if tier is None or tier["ShardCost"] > acc.claw or tier["GoldCost"] > acc.gold:
            break
        acc.claw -= tier["ShardCost"]
        acc.gold -= tier["GoldCost"]
        spend["spirit"] = spend.get("spirit", 0) + tier["GoldCost"]
        acc.claw_level += 1
    skill_target = min(9, max(1, math.ceil(9 * min(acc.cleared_by[0], 150) / 150)))
    while acc.skill < skill_target and acc.cleared_by[0] >= unlock_stage("Skill"):
        cost = round(SKILL_LEVEL[acc.skill]["Gold"] * 1.5) * 6
        if cost > acc.gold:
            break
        acc.gold -= cost
        spend["skill"] = spend.get("skill", 0) + cost
        acc.skill += 1
    for system, row in (("GoldProduction", HQ["Gold"]), ("FeatherProduction", HQ["Wing"]), ("RedDiamondProduction", HQ["Diamond"])):
        if system not in acc.built and acc.cleared_by[0] >= unlock_stage(system) and acc.gold >= row["BuildCost"]:
            acc.gold -= row["BuildCost"]
            acc.built.add(system)
            spend["build"] = spend.get("build", 0) + row["BuildCost"]


def claw_tier(level):
    for tier in CLAW_TIER:
        if level < tier["LevelCount"]:
            return tier
        level -= tier["LevelCount"]
    return None


def dungeon_tier(kind, acc):
    rows = DUNGEON_TIER.get(kind, [])
    best = None
    for r in rows:
        if r.get("ReferenceCombatPower", 0) <= acc.cp():
            best = r
    return best


def wing_max(acc):
    return min(WING["WingMaxCap"], WING["WingStartMax"] + WING["WingMaxPerLevel"] * (acc.account_level - 1))


def spend_wings(acc, cost):
    if acc.wings < cost:
        return False
    acc.wings -= cost
    acc.account_exp += ACCOUNT["AccountExperiencePerWing"] * cost
    need = ACCOUNT["AccountLevelExperienceBase"] + ACCOUNT["AccountLevelExperienceStep"] * acc.account_level
    while acc.account_exp >= need:
        acc.account_exp -= need
        acc.account_level += 1
        acc.wings = max(acc.wings, wing_max(acc))
        need = ACCOUNT["AccountLevelExperienceBase"] + ACCOUNT["AccountLevelExperienceStep"] * acc.account_level
    return True


def simulate(name, p, rows, greedy=False):
    acc = Account()
    acc.greedy = greedy
    clear_ratio = {}
    summary = dict(name=name, stall_days=0, first_stall=0, surplus_days=0, easy_done=0, hard_done=0, hell_done=0, wing_blocked_runs=0)
    phase_gen = [0.0, 0.0, 0.0]
    phase_spend = [0.0, 0.0, 0.0]
    for day in range(1, MAX_DAYS + 1):
        gen = {}
        spend = {}
        acc.wings = min(wing_max(acc), acc.wings + 24 * 3600 // WING["WingRegenSeconds"]) if acc.wings < wing_max(acc) else acc.wings
        acc.wings += WING["WingDailyFree"] + p["session_min"] * 60 // WING["WingRegenSeconds"]
        if p["ads"]:
            acc.wings += WING["AdWingAmount"] * WING["AdWingDailyCount"]
        if acc.cleared_by[0] >= unlock_stage("Mission"):
            gen["mission"] = (mission_gold("Daily", p["daily_point"]) + attendance_gold(day)) * reward_gold_scale(acc)
            if day % 7 == 0:
                gen["mission"] += mission_gold("Weekly", p["weekly_point"]) * reward_gold_scale(acc)
        if acc.cleared_by[0] >= unlock_stage("Supply"):
            top = max(1, acc.cleared_by[acc.diff]) if acc.cleared_by[acc.diff] > 0 else max(1, acc.cleared_by[max(0, acc.diff - 1)])
            top_diff = acc.diff if acc.cleared_by[acc.diff] > 0 else max(0, acc.diff - 1)
            per_hour = idle_gold_per_hour(top_diff, top)
            hours = p["idle_claims"] * IDLE["IdleCapSeconds"] / 3600
            sweep = (p["sweep_ad"] + p["sweep_wing"]) * IDLE["QuickSweepSeconds"] / 3600
            acc.wings -= p["sweep_wing"] * IDLE["QuickSweepWingCost"]
            gen["idle"] = per_hour * hours
            gen["sweep"] = per_hour * sweep
            if acc.cleared_by[0] >= unlock_stage("Equipment"):
                acc.tickets_in += IDLE["IdleTicketPerHour"] * (hours + sweep) * DIFF[top_diff].get("TicketMultiplier", 1)
        if "FeatherProduction" in acc.built:
            acc.wings += HQ["Wing"]["ProductionAmount"] * min(p["idle_claims"], 24 * 3600 // HQ["Wing"]["ProductionSeconds"])
        if "GoldProduction" in acc.built:
            gen["headquarters"] = HQ["Gold"]["ProductionAmount"] * reward_gold_scale(acc) * min(p["idle_claims"], 24 * 3600 // HQ["Gold"]["ProductionSeconds"])
        if acc.cleared_by[0] >= unlock_stage("Dungeon"):
            if acc.dungeon_open_day == 0:
                acc.dungeon_open_day = day
            tier = dungeon_tier("Gold", acc)
            gen["dungeon"] = DUNGEON["DailyBookmarks"] * (tier["RewardAmount"] if tier else 0)
        if acc.cleared_by[0] >= unlock_stage("EquipmentDungeon"):
            tier = dungeon_tier("Equipment", acc)
            acc.tickets_in += DUNGEON["DailyBookmarks"] * (tier["RewardAmount"] if tier else 0)
        if acc.cleared_by[0] >= unlock_stage("ElementDungeon"):
            tier = dungeon_tier("Element", acc)
            acc.claw += DUNGEON["DailyBookmarks"] * MAIN_ELEMENT_RUNS_PER_WEEK / 14 * (tier["RewardAmount"] if tier else 0)
        acc.gold += sum(gen.values())
        runs = p["runs"][day % 2]
        wins_new = 0
        for _ in range(runs):
            if acc.diff > 2:
                break
            next_stage = acc.cleared_by[acc.diff] + 1
            grow(acc, min(next_stage, 150), spend)
            side_sinks(acc, spend)
            rec = recommended(acc.diff, min(next_stage, 150))
            if next_stage <= 150 and (acc.cp() >= rec or greedy):
                stage = next_stage
                first = True
                if acc.diff == 0:
                    clear_ratio[stage] = acc.cp() / rec
            else:
                stage = max(1, acc.cleared_by[acc.diff])
                first = False
                if acc.cleared_by[acc.diff] == 0:
                    stage = 1
            cost = zone_of(stage)["WingCost"]
            if not spend_wings(acc, cost):
                summary["wing_blocked_runs"] += 1
                break
            g = run_gold(acc.diff, stage)
            gen["run"] = gen.get("run", 0) + g
            acc.gold += g
            if first:
                fc = first_clear_gold(acc.diff, stage)
                gen["first_clear"] = gen.get("first_clear", 0) + fc
                acc.gold += fc
                acc.cleared_by[acc.diff] = stage
                if acc.cleared_by[0] >= unlock_stage("Equipment"):
                    acc.tickets_in += REWARD["ClearEquipmentTicket"] * DIFF[acc.diff].get("TicketMultiplier", 1)
                wins_new += 1
                if stage == 150:
                    key = ("easy_done", "hard_done", "hell_done")[acc.diff]
                    summary[key] = day
                    acc.diff += 1
                    if acc.diff > 2:
                        break
        if acc.diff > 2:
            acc.diff = 2
            finished = True
        else:
            finished = False
        grow(acc, min(acc.cleared_by[acc.diff] + 1, 150), spend)
        side_sinks(acc, spend)
        gen_total = sum(gen.values()) + spend.get("gen_bloodline_tier", 0)
        spend_total = sum(v for k, v in spend.items() if not k.startswith("gen_"))
        next_stage = min(acc.cleared_by[acc.diff] + 1, 150)
        rec = recommended(acc.diff, next_stage)
        stalled = (not finished) and acc.cp() < rec
        surplus = (not stalled) and acc.gold > 2 * max(gen_total, 1)
        if stalled:
            summary["stall_days"] += 1
            if summary["first_stall"] == 0:
                summary["first_stall"] = day
        if surplus:
            summary["surplus_days"] += 1
        phase_gen[acc.diff] += gen_total
        phase_spend[acc.diff] += spend_total
        rows.append([
            name, day, ["쉬움", "어려움", "지옥"][acc.diff], "%d-%d" % ((max(1, acc.cleared_by[acc.diff]) - 1) // 10 + 1, (max(1, acc.cleared_by[acc.diff]) - 1) % 10 + 1) if acc.cleared_by[acc.diff] else "0", wins_new, runs,
            round(gen.get("run", 0)), round(gen.get("first_clear", 0)), round(gen.get("idle", 0)), round(gen.get("sweep", 0)), round(gen.get("headquarters", 0)), round(gen.get("mission", 0)), round(gen.get("dungeon", 0)), round(spend.get("gen_bloodline_tier", 0)), round(gen_total),
            round(spend.get("elpis_level", 0)), round(spend.get("elpis_star", 0)), round(spend.get("bloodline", 0)), round(spend.get("equipment", 0)), round(spend.get("spirit", 0)), round(spend.get("skill", 0)), round(spend.get("build", 0)), round(spend_total),
            round(acc.gold), round(acc.cp()), round(rec), acc.level, acc.stars, acc.blood, min(acc.equip), acc.claw_level, acc.skill, acc.wings, acc.account_level,
            "막힘" if stalled else ("남음" if surplus else ""),
        ])
        if finished:
            break
    summary["clear_ratio"] = clear_ratio
    summary["phase_gen"] = phase_gen
    summary["phase_spend"] = phase_spend
    summary["final_gold"] = acc.gold
    summary["equip"] = list(acc.equip)
    summary["claw_level"] = acc.claw_level
    summary["tickets_left"] = round(acc.tickets_in - sum(acc.tickets_used))
    summary["last_day"] = day
    return summary


def equipment_total_gold():
    total = 0
    for row in EQUIP:
        for level in range(1, EQUIP_CFG["MaxLevel"]):
            total += round(row["GoldBase"] * math.pow(row["GoldGrowth"], level - 1))
    return total


def main():
    header = ["플레이어", "일차", "난이도", "최고클리어", "새클리어", "판수",
              "생성_판", "생성_첫클리어", "생성_방치", "생성_빠른정화", "생성_본부", "생성_미션출석", "생성_기록의서", "생성_혈통칭호", "생성_합",
              "소모_엘피스레벨", "소모_엘피스별", "소모_혈통", "소모_장비", "소모_속성강화", "소모_스킬", "소모_건설", "소모_합",
              "잔고", "전투력", "다음권장", "엘피스Lv", "별", "혈통Lv", "장비최저Lv", "주력속성Lv", "스킬Lv", "깃털", "계정Lv", "판정"]
    rows = []
    summaries = []
    for name, p in PLAYERS.items():
        summaries.append(simulate(name, p, rows))
    greedy = {name: simulate(name, p, [], greedy=True)["clear_ratio"] for name, p in PLAYERS.items()}
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", encoding="utf-8-sig", newline="") as f:
        f.write("\t".join(header) + "\n")
        for r in rows:
            f.write("\t".join(str(x) for x in r) + "\n")
        f.write("\n")
        f.write("\t".join(["플레이어", "쉬움끝", "어려움끝", "지옥끝", "마지막일", "막힌날수", "첫막힌날", "남는날수", "깃털막힌판", "쉬움생성", "쉬움소모", "쉬움비율", "어려움생성", "어려움소모", "어려움비율", "지옥생성", "지옥소모", "지옥비율", "끝잔고", "장비레벨"]) + "\n")
        for s in summaries:
            ratios = [s["phase_gen"][i] / s["phase_spend"][i] if s["phase_spend"][i] else 0 for i in range(3)]
            f.write("\t".join(str(x) for x in [s["name"], s["easy_done"], s["hard_done"], s["hell_done"], s["last_day"], s["stall_days"], s["first_stall"], s["surplus_days"], s["wing_blocked_runs"],
                                                round(s["phase_gen"][0]), round(s["phase_spend"][0]), round(ratios[0], 2),
                                                round(s["phase_gen"][1]), round(s["phase_spend"][1]), round(ratios[1], 2),
                                                round(s["phase_gen"][2]), round(s["phase_spend"][2]), round(ratios[2], 2),
                                                round(s["final_gold"]), s["equip"]]) + "\n")
        f.write("\n다 쓰는 계정 판 들어가기 전 전투력 ÷ 권장, 장비는 받은 강화권만큼 산다\t" + "\t".join("%d-%d" % ((st - 1) // 10 + 1, (st - 1) % 10 + 1) for st in range(1, GREEDY_LAST_STAGE + 1)) + "\n")
        for name, ratio in greedy.items():
            f.write(name + "\t" + "\t".join("%.2f" % ratio.get(st, 0) for st in range(1, GREEDY_LAST_STAGE + 1)) + "\n")
        f.write("\n장비 250 여섯 부위 골드 합\t%d\n" % equipment_total_gold())
        for st in (1, 2, 10, 50, 100, 150):
            f.write("한 판 수입 %d (처치 골드 원값 / 쉬움 / 어려움 / 지옥)\t%d\t%d\t%d\t%d\n" % (st, round(kill_gold(st)), run_gold(0, st), run_gold(1, st), run_gold(2, st)))
        for d in range(3):
            f.write("권장 전투력 %s 1-1 / 15-10\t%d\t%d\n" % (["쉬움", "어려움", "지옥"][d], round(recommended(d, 1)), round(recommended(d, 150))))
    for s in summaries:
        print(s["name"], {k: (v if not isinstance(v, list) or k == "equip" else [round(x) for x in v]) for k, v in s.items() if k not in ("name", "clear_ratio")})
    for name, ratio in greedy.items():
        print("greedy", name, [round(ratio.get(st, 0), 2) for st in range(10, GREEDY_LAST_STAGE + 1, 10)])
    print("equipment_total_gold", equipment_total_gold())
    print("run_gold", [(st, round(kill_gold(st)), run_gold(0, st), run_gold(1, st), run_gold(2, st)) for st in (1, 2, 10, 50, 100, 150)])
    assert sum(p["Size"] for p in PHASES[1]) * enemy_gold("Tank") <= kill_gold(1) <= sum(p["Size"] for p in PHASES[1]) * enemy_gold("Gunner")
    assert recommended(0, 150) == STAGES[150]["RecommendedCombatPower"]
    assert abs(Account().cp() - (BASE_ATTACK * ATTACK_CP + BASE_HP * HP_CP)) < 1e-9
    probe = Account()
    probe.cleared_by[0] = 10
    assert probe.equip_cp() == 0
    assert all(len(r) >= GREEDY_LAST_STAGE for r in greedy.values())
    assert abs(blood_sum(BLOOD_ATTACK, 3) - sum(BLOOD_ATTACK["BaseValue"] * math.pow(BLOOD_ATTACK["ValueGrowth"], k) for k in range(3))) < 1e-9


if __name__ == "__main__":
    main()
