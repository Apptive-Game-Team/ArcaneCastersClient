using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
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

        [TestCase("['add',2,['mul',4,5]]", "22")]
        [TestCase("['sub',10,['abs',-2]]", "8")]
        [TestCase("['round',2.5]", "3")]
        [TestCase("['ceil',0.2]", "1")]
        [TestCase("['min',4,3]", "3")]
        [TestCase("['div',1,0]", "—")]
        [TestCase("['unknown',7]", "—")]
        [TestCase("['mul',2]", "—")]
        [TestCase("['add',1,'$(calc:result)']", "—")]
        public void FormulaUsesOnlySupportedOperations(string expression, string expected)
        {
            var type = Runtime("Data.Magic.CombinedMagicData");
            object magic = Activator.CreateInstance(type);
            type.GetField("displayStats").SetValue(magic, new JObject
            {
                ["calculations"] = new JObject { ["result"] = JToken.Parse(expression) }
            });
            var expand = Runtime("Data.Magic.MagicBookDetailText").GetMethod("Expand",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreEqual(expected, expand.Invoke(null, new[] { magic, "$(calc:result)" }));
        }

        [Test]
        public void DisplayStatsSurviveCacheRoundTripAndBadSiblings()
        {
            var type = Runtime("Data.Magic.MagicInfoResponse");
            const string json = "{'magics':[{'name':'legacy'},{'displayStats':42}," +
                "{'displayStats':{'calculations':{'double':['mul',2,3]}}}]}";
            var codec = Runtime("Global.Serialization.JsonCodec");
            var read = codec.GetMethod("Deserialize").MakeGenericMethod(type);
            var first = read.Invoke(null, new object[] { json });
            var saved = codec.GetMethod("Serialize").Invoke(null, new[] { first });
            var second = read.Invoke(null, new[] { saved });
            var magics = (IList)type.GetField("magics").GetValue(second);
            Assert.AreEqual(3, magics.Count);
            var field = Runtime("Data.Magic.MagicInfoDto").GetField("displayStats");
            Assert.IsNull(field.GetValue(magics[0]));
            Assert.AreEqual(3, (int)((JToken)field.GetValue(magics[2]))["calculations"]["double"][2]);
        }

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

            IEnumerator Check(string name, string settings, params string[] expected)
            {
                object magic = Activator.CreateInstance(magicType);
                magicType.GetField("serverName").SetValue(magic, name);
                if (settings != null) magicType.GetField("displayStats").SetValue(magic, JToken.Parse(settings));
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
                yield return Check("plain", null, "체력: 120", "지속 시간: 60초");

                yield return Check("plain", "{'replace':{'hp':{'value':'$(calc:bad)'}},'calculations':{'bad':['div',1,0]}}",
                    "체력: 120", "지속 시간: 60초");

                Set(("wind_totem", "hp", 90), ("wind_totem", "damage", 10),
                    ("wind_totem", "attack_interval", 1), ("wind_totem", "push_range_x", 3),
                    ("wind_totem", "push_range_y", 1), ("wind_totem", "push_range_z", 6));
                yield return Check("wind_totem", @"{
                  ""add"": [
                    {""unit"":""seconds"",""label"":""duration"",""value"":""$(calc:lifetime)""},
                    {""label"":""pushArea"",""value"":""$(self:push_range_x) × $(self:push_range_z)""},
                    {""unit"":""seconds"",""label"":""pushInterval"",""value"":""0.5""}
                  ],
                  ""exclude"": [""damage"",""attack_interval""],
                  ""calculations"": {
                    ""lifetime"": [
                      ""trunc"",
                      [
                        ""div"",
                        [""mul"",""$(self:hp)"",""$(self:attack_interval)""],
                        ""$(self:damage)""
                      ]
                    ]
                  }
                }",
                    "체력: 90", "지속 시간: 9초", "밀어내는 범위: 3 × 6", "밀어내기 간격: 0.5초");

                Set(("dragon_tower", "attack_interval", 1.5f), ("dragon_flame", "damage", 37),
                    ("dragon_flame", "speed", 7));
                yield return Check("dragon_tower", @"{
                  ""add"": [
                    {""label"":""flameDamage"",""value"":""$(dragon_flame:damage)""},
                    {""label"":""largeFlame"",""value"":""$(calc:largeFlame)""},
                    {""label"":""flameSpeed"",""value"":""$(dragon_flame:speed)""},
                    {""label"":""blastRadius"",""value"":""1""}
                  ],
                  ""replace"": {
                    ""attack_interval"": {""label"":""launchInterval""}
                  },
                  ""calculations"": {
                    ""largeFlame"": [
                      ""mul"",
                      [""trunc"",""$(dragon_flame:damage)""],
                      2
                    ]
                  }
                }",
                    "발사 간격: 1.5초", "화염탄 기본 피해: 37",
                    "대형 유닛 피해: 74", "화염탄 속도: 7", "폭발 반경: 1");

                LocalizationSettings.SelectedLocale = AssetDatabase.LoadAssetAtPath<Locale>(
                    "Assets/Localization/English (en).asset");
                Set(("healing_totem", "damage", -45), ("healing_totem", "attack_interval", 0.75f),
                    ("healing_totem", "duration", 60), ("healing_totem", "battery_capacity", 803),
                    ("healing_totem", "battery_initial_percent", 25), ("healing_totem", "battery_charge_per_second", 0));
                yield return Check("healing_totem", @"{
                  ""add"": [
                    {""label"":""batteryCapacity"",""value"":""$(calc:capacity)""},
                    {""label"":""initialCharge"",""value"":""$(calc:initial) ($(calc:percent)%)""},
                    {""unit"":""perSecond"",""label"":""chargeRate"",""value"":""$(calc:charge)""}
                  ],
                  ""replace"": {
                    ""damage"": {""label"":""healLimit"",""value"":""$(calc:healLimit)""},
                    ""attack_interval"": {""label"":""healInterval""}
                  },
                  ""calculations"": {
                    ""charge"": [
                      ""max"",
                      0,
                      [
                        ""trunc"",
                        [""fallback"",""$(self:battery_charge_per_second)"",50]
                      ]
                    ],
                    ""initial"": [
                      ""floor"",
                      [
                        ""div"",
                        [""mul"",""$(calc:capacity)"",""$(calc:percent)""],
                        100
                      ]
                    ],
                    ""percent"": [
                      ""clamp"",
                      [
                        ""trunc"",
                        [""fallback"",""$(self:battery_initial_percent)"",30]
                      ],
                      0,
                      100
                    ],
                    ""capacity"": [
                      ""max"",
                      1,
                      [
                        ""trunc"",
                        [""fallback"",""$(self:battery_capacity)"",600]
                      ]
                    ],
                    ""healLimit"": [
                      ""max"",
                      0,
                      [
                        ""mul"",
                        -1,
                        [""trunc"",""$(self:damage)""]
                      ]
                    ]
                  }
                }",
                    "Max heal per use: 45", "Duration: 60s", "Heal interval: 0.75s",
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
