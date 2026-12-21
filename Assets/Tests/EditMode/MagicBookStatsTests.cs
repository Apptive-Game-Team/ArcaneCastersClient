using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace WordOnline.Tests
{
    public class MagicBookStatsTests
    {
        private static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType(name)).First(t => t != null);

        [UnityTest]
        public IEnumerator DefaultsAndOverridesFollowCurrentParameters()
        {
            var sourceType = Runtime("Data.GameConfig.ParametersDataSource");
            var rowType = Runtime("Data.GameConfig.GameParameterData");
            var magicType = Runtime("Data.Magic.CombinedMagicData");
            var build = Runtime("Data.Magic.MagicBookDetailText").GetMethod("GetStatsAsync");
            var previousLocale = LocalizationSettings.SelectedLocale;
            var existing = Object.FindObjectOfType(sourceType);
            var source = (Component)sourceType.GetProperty("Instance",
                BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).GetValue(null);
            var field = sourceType.GetField("parameters", BindingFlags.NonPublic | BindingFlags.Instance);
            object previous = field.GetValue(source);

            void Set(params (string owner, string key, float value)[] rows)
            {
                var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(rowType));
                foreach (var row in rows)
                {
                    object data = Activator.CreateInstance(rowType);
                    rowType.GetField("gameObjectName").SetValue(data, row.owner);
                    rowType.GetField("paramName").SetValue(data, row.key);
                    rowType.GetField("value").SetValue(data, row.value);
                    list.Add(data);
                }
                field.SetValue(source, list);
            }

            IEnumerator Check(string name, params string[] expected)
            {
                object magic = Activator.CreateInstance(magicType);
                magicType.GetField("serverName").SetValue(magic, name);
                var task = (Task<string>)build.Invoke(null, new[] { magic, (object)false });
                float deadline = Time.realtimeSinceStartup + 15f;
                while (!task.IsCompleted && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.That(task.IsCompleted, Is.True, name);
                Assert.That(task.GetAwaiter().GetResult(), Is.EqualTo(string.Join("\n", expected)), name);
            }

            try
            {
                LocalizationSettings.SelectedLocale = AssetDatabase.LoadAssetAtPath<Locale>(
                    "Assets/Localization/Korean (South Korea) (ko-KR).asset");
                Set(("plain", "hp", 120), ("plain", "mass", 99), ("plain", "duration", 60));
                yield return Check("plain", "체력: 120", "지속 시간: 60초");

                Set(("wind_totem", "hp", 90), ("wind_totem", "damage", 10),
                    ("wind_totem", "attack_interval", 1), ("wind_totem", "push_range_x", 3),
                    ("wind_totem", "push_range_y", 1), ("wind_totem", "push_range_z", 6));
                yield return Check("wind_totem", "체력: 90", "지속 시간: 9초", "밀어내는 범위: 3 × 6", "밀어내기 간격: 0.5초");

                Set(("dragon_tower", "attack_interval", 1.5f), ("dragon_flame", "damage", 37),
                    ("dragon_flame", "speed", 7));
                yield return Check("dragon_tower", "발사 간격: 1.5초", "화염탄 기본 피해: 37",
                    "대형 유닛 피해: 74", "화염탄 속도: 7", "폭발 반경: 1");

                LocalizationSettings.SelectedLocale = AssetDatabase.LoadAssetAtPath<Locale>(
                    "Assets/Localization/English (en).asset");
                Set(("healing_totem", "damage", -45), ("healing_totem", "attack_interval", 0.75f),
                    ("healing_totem", "duration", 60), ("healing_totem", "battery_capacity", 803),
                    ("healing_totem", "battery_initial_percent", 25), ("healing_totem", "battery_charge_per_second", 0));
                yield return Check("healing_totem", "Max heal per use: 45", "Duration: 60s", "Heal interval: 0.75s",
                    "Battery capacity: 803", "Starting charge: 200 (25%)", "Recharge rate: 0/s");
            }
            finally
            {
                field.SetValue(source, previous);
                if (existing == null && source != null)
                    Object.DestroyImmediate(source.gameObject);
                LocalizationSettings.SelectedLocale = previousLocale;
            }
        }
    }
}
