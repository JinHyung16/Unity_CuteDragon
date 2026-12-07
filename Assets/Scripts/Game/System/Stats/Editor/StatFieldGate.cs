using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.System
{
    public static class StatFieldGate
    {
        private static StatFieldType[] DerivedArray = new StatFieldType[]
        {
            StatFieldType.GunFireInterval,
            StatFieldType.FireRate,
        };

        [MenuItem("Tools/GameData/Validate Stat Fields")]
        private static void Check()
        {
            var type = typeof(StatSnapshot);
            var snapshot = new StatSnapshot();

            var declared = new Dictionary<string, FieldInfo>();
            var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
            for(int i = 0; i < fields.Length; ++i)
            {
                var field = fields[i];
                if (field.FieldType == typeof(double) || field.FieldType == typeof(int)
                    || field.FieldType == typeof(bool))
                {
                    declared.Add(field.Name, field);
                }
            }

            var members = (StatFieldType[])Enum.GetValues(typeof(StatFieldType));
            var noField = new List<string>();
            var unreachable = new List<string>();
            for(int i = 0; i < members.Length; ++i)
            {
                var member = members[i];
                if (member == StatFieldType.None || IsDerived(member))
                {
                    continue;
                }

                FieldInfo field;
                if (declared.TryGetValue(member.ToString(), out field) == false)
                {
                    noField.Add(member.ToString());
                    continue;
                }

                if (field.FieldType == typeof(bool))
                {
                    field.SetValue(snapshot, true);
                    if (snapshot.Value(member) != 1.0)
                    {
                        unreachable.Add(member.ToString());
                    }
                    field.SetValue(snapshot, false);
                    continue;
                }

                if (field.FieldType == typeof(int))
                {
                    field.SetValue(snapshot, 7);
                    if (snapshot.Value(member) != 7.0)
                    {
                        unreachable.Add(member.ToString());
                    }
                    field.SetValue(snapshot, 0);
                    continue;
                }

                field.SetValue(snapshot, 7.0);
                if (snapshot.Value(member) != 7.0)
                {
                    unreachable.Add(member.ToString());
                }
                field.SetValue(snapshot, 0.0);
            }

            var noMember = new List<string>();
            foreach (var pair in declared)
            {
                StatFieldType parsed;
                if (Enum.TryParse<StatFieldType>(pair.Key, false, out parsed) == false)
                {
                    noMember.Add(pair.Key);
                }
            }

            var report = new StringBuilder();
            report.AppendLine($"스탯 필드 게이트 — enum {members.Length - 1 - DerivedArray.Length}멤버(파생 {DerivedArray.Length} 제외) · 필드 {declared.Count}개");
            report.AppendLine($"  같은 이름 필드가 없는 enum 멤버 {noField.Count}"
                + (noField.Count > 0 ? " : " + string.Join(", ", noField) : ""));
            report.AppendLine($"  enum 에 없는 필드 {noMember.Count}"
                + (noMember.Count > 0 ? " : " + string.Join(", ", noMember) : ""));
            report.AppendLine($"  Value(멤버) 가 그 필드를 안 돌려주는 것 {unreachable.Count}"
                + (unreachable.Count > 0 ? " : " + string.Join(", ", unreachable) : ""));

            if (noField.Count + noMember.Count + unreachable.Count == 0)
            {
                Debug.Log(report.ToString());
                return;
            }
            Debug.LogError(report.ToString());
        }

        private static bool IsDerived(StatFieldType member)
        {
            for(int i = 0; i < DerivedArray.Length; ++i)
            {
                if (DerivedArray[i] == member)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
