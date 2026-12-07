import json
import math
import os
import sys
from collections import defaultdict

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Assets", "GameData"))
OUT = os.path.join(os.environ.get("LOCALAPPDATA", ""), "Temp", "claude", "C--jinhyeong-project-Unity-CuteDragon", "e91f0066-1eff-4be5-b550-0252116ae304", "scratchpad", "balance", "한판시간.tsv")

COMPLETIONS = [0.0, 0.2, 0.4, 0.6, 0.8, 1.0]
GROWTHS = {"맞게": 1.0, "세게": 2.0}
UPGRADE_MULT = 1.15
BREAKTHROUGH_MULT = 1.5
DESCEND_SECONDS = 2.0
KILL_RATE_FIRST = 5.1
KILL_RATE_GROWTH = 0.177
LEGION_FOCUS = 1.75
BOSS_ENTRY_SECONDS = 2.0


def load(name):
    with open(os.path.join(ROOT, name + ".json"), encoding="utf-8") as f:
        return json.load(f)


def one(name):
    return load(name)[0]


def by_id(rows, key="Id"):
    return {r[key]: r for r in rows}


D = {}


def tables():
    D["stage"] = by_id(load("StageData"))
    D["phase"] = defaultdict(list)
    for r in load("StagePhaseData"):
        D["phase"][r["StageId"]].append(r)
    for v in D["phase"].values():
        v.sort(key=lambda r: r["PhaseNumber"])
    D["phase_type"] = by_id(load("StagePhaseTypeData"), "NodeType")
    D["weight"] = defaultdict(list)
    for r in load("StagePhaseEnemyWeightData"):
        D["weight"][r["StagePhaseId"]].append(r)
    D["charge"] = by_id(load("StageChargeWaveData"))
    D["meteor"] = by_id(load("StageMeteorWaveData"))
    D["enemy_stat"] = by_id(load("EnemyStatData"), "EnemyType")
    D["enemy"] = by_id(load("EnemyData"), "EnemyType")
    D["legion"] = by_id(load("LegionBossData"))
    D["zone"] = load("ZoneData")
    D["difficulty"] = load("DifficultyData")
    D["scaling"] = one("StageScalingConfigData")
    D["field"] = one("CombatFieldConfigData")
    D["stage_cfg"] = one("StageConfigData")
    D["charge_cfg"] = one("ChargeEnemyConfigData")
    D["elpis_stat"] = one("ElpisStatConfigData")
    D["augment_cfg"] = one("AugmentConfigData")
    D["power_cfg"] = one("CombatPowerConfigData")
    D["skill_value"] = load("SkillValueData")
    D["augment_skill"] = load("AugmentSkillData")


def zone_of(stage_number):
    for z in D["zone"]:
        if z["StageNumberFrom"] <= stage_number <= z["StageNumberTo"]:
            return z
    raise KeyError(stage_number)


def hp_multiplier(difficulty, stage_number):
    s = D["scaling"]
    stage_mul = (1 + s["ScaleHpPerStage"]) ** (stage_number - 1)
    zone_mul = zone_of(stage_number)["HpMultiplier"]
    return difficulty["MobHpMultiplier"] * (stage_mul * zone_mul) ** difficulty["StageScalingPower"] * s["ScaleHpBaseMultiplier"]


def wave_ramp(phase_number):
    s = D["scaling"]
    clock = round((phase_number - 1) / (s["Floors"] - 1) * s["ThreatClockMax"])
    return 1 + D["field"]["WaveHpRampPer20Seconds"] * clock / 20


def stat_hp(enemy_type):
    return D["enemy_stat"][D["enemy"][enemy_type]["StatEnemyType"]]["Hp"]


def mean_mob_hp(phase):
    rows = D["weight"][phase["Id"]]
    total = sum(r["Weight"] for r in rows)
    if total <= 0:
        return 0.0
    return sum(stat_hp(r["EnemyType"]) * r["Weight"] for r in rows) / total


def base_attack():
    e = D["elpis_stat"]
    return e["BaseFirepower"] * e["DamagePerFirepower"] / e["BaseShotsPerSecond"]


def combat_power_per_attack():
    e = D["elpis_stat"]
    p = D["power_cfg"]
    hp_per_attack = e["BaseMaxHp"] / base_attack()
    return p["AttackWeight"] + hp_per_attack * p["HealthWeight"] + e["BaseCriticalChance"] * p["CriticalRateWeight"] + e["BaseCriticalDamage"] * p["CriticalDamageWeight"]


def crit_factor():
    e = D["elpis_stat"]
    return 1 + e["BaseCriticalChance"] * (e["BaseCriticalDamage"] - 1)


def skill_rates():
    per = defaultdict(dict)
    for r in D["skill_value"]:
        if r["ValueOperationType"] == "Set" and r["AugmentValueType"] in ("Ratio", "Interval", "Count"):
            per[r["SkillId"]][r["AugmentValueType"]] = r["Value"]
    pickable = {r["SkillId"] for r in D["augment_skill"]}
    rates = {}
    for sid, v in per.items():
        if sid in pickable and v.get("Interval", 0) > 0 and "Ratio" in v:
            rates[sid] = v["Ratio"] / 100 * v.get("Count", 1) / v["Interval"]
    start = [r["SkillId"] for r in D["augment_skill"] if r["StartOwned"]]
    start_rate = rates[start[0]]
    others = [rates[s] for s in sorted(rates) if s not in start]
    return start_rate, sum(others) / len(others)


def model_dps(attack, cards, completion):
    cfg = D["augment_cfg"]
    start_rate, other_rate = D["skill_rates"]
    skill_cards = round(completion * cards)
    owned = min(cfg["SkillSlotCount"], 1 + skill_cards)
    upgrades = max(0, skill_cards - (owned - 1))
    breakthroughs = upgrades // cfg["BreakthroughEvery"]
    plain = upgrades - breakthroughs
    per_skill = (UPGRADE_MULT ** (plain / owned)) * (BREAKTHROUGH_MULT ** (breakthroughs / owned))
    skill = (start_rate + other_rate * (owned - 1)) * per_skill
    basic = D["elpis_stat"]["BaseShotsPerSecond"]
    return attack * (basic + skill) * D["crit"] * D["hit_rate"]


def dps(attack, cards, completion, phase_number):
    # shortcut: 2026-10-29 쉬움 봇 네 판(1-5, 2-5, 5-5, 1-10) 웨이브별 공격력당 처치 속도에 맞춘 곡선, 봇 덱이 바뀌면 다시 잰다
    measured = KILL_RATE_FIRST * math.exp(KILL_RATE_GROWTH * (phase_number - 1))
    return attack * measured * model_dps(1, cards, completion) / model_dps(1, cards, 1.0)


def run_seconds(difficulty, stage_id, attack, completion):
    stage = D["stage"][stage_id]
    number = stage["StageNumber"]
    cfg = D["stage_cfg"]
    acfg = D["augment_cfg"]
    hp_mul = hp_multiplier(difficulty, number)
    chapter = zone_of(number)["ChapterNumber"]
    elite_hp_base = D["enemy_stat"]["Elite"]["Hp"]
    solo_from = cfg["SoloDivisionBossFromChapter"]
    total = cfg["StageStartSeconds"]
    cards = acfg["FirstWaveLevelUps"]
    division_total = 0.0
    battle_times = []
    D["last_legion"] = 0.0
    for p in D["phase"][stage_id]:
        n = p["PhaseNumber"]
        ramp = wave_ramp(n)
        d = dps(attack, cards, completion, n)
        if p["PhaseType"] == "Meteor":
            total += D["meteor"][stage_id]["DurationSeconds"] + cfg["WaveGapSeconds"]
            cards += acfg["LevelUpsPerWave"]
            continue
        if p["PhaseType"] == "Charge":
            c = D["charge"][stage_id]
            cc = D["charge_cfg"]
            total += cc["WarnSeconds"] + c["Count"] * (cc["VolleyGapMin"] + cc["VolleyGapMax"]) / 2 + cfg["WaveGapSeconds"]
            cards += acfg["LevelUpsPerWave"]
            continue
        if p["PhaseType"] == "Legion":
            boss = D["legion"][stage["LegionBossId"]]
            hp = stat_hp("LegionBoss") * boss["HpMultiplier"] * hp_mul * ramp
            legion = hp / (d * LEGION_FOCUS)
            total += cfg["BossWarningSeconds"] + BOSS_ENTRY_SECONDS + legion
            D["last_legion"] = legion
            continue
        mobs = p["Size"] * mean_mob_hp(p) * hp_mul * ramp
        elites = p["DivisionBossCount"] + D["phase_type"][p["PhaseType"]]["EliteCount"]
        solo = p["DivisionBossCount"] > 0 and n != stage["FinalPhaseNumber"] and chapter >= solo_from
        elite_hp = elite_hp_base * hp_mul * ramp * (cfg["SoloDivisionBossHpMultiplier"] if solo else 1)
        elite_time = elites * elite_hp / d
        groups = max(1, math.ceil(p["Size"] / p["GroupSize"])) if p["GroupSize"] > 0 else 1
        arrival = DESCEND_SECONDS + (groups - 1) * (p["GroupIntervalMinSeconds"] + p["GroupIntervalMaxSeconds"]) / 2
        mob_time = arrival + mobs / d
        wave = mob_time + elite_time + (cfg["BossWarningSeconds"] if solo else 0) + cfg["WaveGapSeconds"]
        division_total += elite_time
        battle_times.append(mob_time)
        total += wave
        cards += acfg["LevelUpsPerWave"] + elites * acfg["DivisionKillLevelUps"]
    D["last_cards"] = cards
    D["last_division"] = division_total
    D["last_wave_mean"] = sum(battle_times) / len(battle_times) if battle_times else 0
    return total


def proper_attack(difficulty_index, stage_id):
    per = D["cp_per_attack"]
    if difficulty_index == 0:
        return D["stage"][stage_id]["RecommendedCombatPower"] / per
    prev_end = proper_attack(difficulty_index - 1, max(D["stage"]))
    d = D["difficulty"][difficulty_index]
    return prev_end * hp_multiplier(d, D["stage"][stage_id]["StageNumber"]) / hp_multiplier(d, 1)


def prepare():
    tables()
    D["crit"] = crit_factor()
    D["skill_rates"] = skill_rates()
    D["cp_per_attack"] = combat_power_per_attack()
    D["hit_rate"] = 0.6


def main():
    prepare()
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    cols = ["난이도", "스테이지", "구역-번호", "성장", "완성도", "공격력", "한판초", "한판분", "군단장초", "사단장합초", "교전웨이브평균초", "카드수"]
    rows = []
    for di, diff in enumerate(D["difficulty"]):
        for sid in sorted(D["stage"]):
            st = D["stage"][sid]
            z = zone_of(st["StageNumber"])
            label = "%d-%d" % (z["ChapterNumber"], st["StageNumber"] - z["StageNumberFrom"] + 1)
            base = proper_attack(di, sid)
            for gname, gmul in GROWTHS.items():
                for c in COMPLETIONS:
                    sec = run_seconds(diff, sid, base * gmul, c)
                    rows.append([diff["StageLevelType"], sid, label, gname, "%d%%" % round(c * 100), "%.2f" % (base * gmul), "%.1f" % sec, "%.2f" % (sec / 60), "%.1f" % D["last_legion"], "%.1f" % D["last_division"], "%.1f" % D["last_wave_mean"], D["last_cards"]])
    with open(OUT, "w", encoding="utf-8", newline="") as f:
        f.write("\t".join(cols) + "\n")
        for r in rows:
            f.write("\t".join(str(x) for x in r) + "\n")
    print(OUT, len(rows))
    return rows


def self_check():
    prepare()
    easy = D["difficulty"][0]
    assert abs(hp_multiplier(easy, 1) - D["scaling"]["ScaleHpBaseMultiplier"]) < 1e-9
    assert wave_ramp(1) == 1.0
    assert dps(10, 2, 0.0, 1) < dps(10, 20, 1.0, 14)
    a = run_seconds(easy, 1, 10, 0.0)
    b = run_seconds(easy, 1, 20, 0.0)
    assert b < a
    print("self-check ok", round(a), round(b), D["skill_rates"], D["cp_per_attack"])


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1] == "--check":
        self_check()
    else:
        main()
