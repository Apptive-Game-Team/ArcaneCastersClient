using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Data.GameConfig;
using Data.Localization;
using Global.Serialization;
using UnityEngine;

namespace Data.Magic
{
    internal static class MagicBookStats
    {
        [Serializable]
        private sealed class Layout
        {
            public string[] exclude = Array.Empty<string>();
            public Dictionary<string, Row> replace = new();
            public Row[] add = Array.Empty<Row>();
        }

        [Serializable]
        private sealed class Row
        {
            public string label = null;
            public string value = null;
            public string unit = null;
        }

        private static Dictionary<string, Layout> layouts;
        private static readonly Layout DefaultLayout = new();

        private static Layout GetLayout(string name)
        {
            if (layouts == null)
            {
                var source = Resources.Load<TextAsset>("MagicBookStats");
                if (source == null || !JsonCodec.TryDeserialize(source.text, out layouts))
                {
                    Debug.LogWarning("마법서 표시 설정을 읽지 못해 기본 능력치를 표시합니다.");
                    layouts = new Dictionary<string, Layout>();
                }
            }

            return name != null && layouts.TryGetValue(name, out var layout) && layout != null
                ? layout : DefaultLayout;
        }

        public static async Task<string> BuildAsync(CombinedMagicData data, bool includeMana)
        {
            var layout = GetLayout(data.serverName);
            var rows = new List<string>();
            var units = new Dictionary<string, string>();

            async Task Add(string key, string value, string unit = null)
            {
                if (string.IsNullOrWhiteSpace(value) || value.Contains("—") || value.Contains("$("))
                    return;
                string label = await LocaleUtils.GetStringAsync("MagicBook", key);
                if (string.IsNullOrWhiteSpace(label) || label == key)
                    return;
                if (!string.IsNullOrEmpty(unit))
                {
                    if (!units.TryGetValue(unit, out string suffix))
                    {
                        suffix = await LocaleUtils.GetStringAsync("MagicBook", "unit." + unit);
                        units[unit] = suffix;
                    }
                    if (string.IsNullOrEmpty(suffix) || suffix == "unit." + unit)
                        return;
                    value += suffix;
                }
                rows.Add($"{label}: {value}");
            }

            // 기본 행의 순서를 유지하면서 지정한 속성만 덮어쓴다.
            async Task Stat(string parameter, string label = null, string unit = null, int minimum = 0)
            {
                if (Array.IndexOf(layout.exclude, parameter) >= 0)
                    return;
                layout.replace.TryGetValue(parameter, out Row change);
                string value;
                if (change?.value != null)
                    value = MagicBookDetailText.Expand(data, change.value);
                else if (MagicBookDetailText.TryRead(data, parameter, out float raw) && raw > minimum)
                    value = MagicBookDetailText.Format(raw);
                else
                    return;

                await Add("stat." + (change?.label ?? label ?? parameter), value, change?.unit ?? unit);
            }

            if (includeMana)
                await Add("filter.manaCost", MagicBookDetailText.Format(CardManaCost.Of(data)));

            bool unit = data.castKind == MagicCastKind.Unit;
            bool building = data.castKind == MagicCastKind.Building;
            await Stat("hp");
            await Stat("damage", unit || building ? "attackDamage" : "damage");
            if (data.castKind == MagicCastKind.Explosion)
                await Stat("radius", "effectRadius");
            await Stat("duration", unit: "seconds");
            await Stat("attack_range");
            await Stat("attack_interval", unit: "seconds");
            if (unit)
                await Stat("speed");
            if (unit || building)
                await Stat("quantity", "summons", minimum: 1);

            foreach (Row row in layout.add)
            {
                if (row?.label != null && row.value != null)
                    await Add("stat." + row.label, MagicBookDetailText.Expand(data, row.value), row.unit);
            }

            return string.Join("\n", rows);
        }

        // 서버에서 여러 값으로 계산하는 항목은 설명과 능력치 표가 같은 계산을 사용한다.
        public static bool TryCalculate(CombinedMagicData data, string key, out float result)
        {
            bool Read(string parameter, out float value) => MagicBookDetailText.TryRead(data, parameter, out value);
            int Battery(string parameter, int fallback) => Read(parameter, out float value) ? (int)value : fallback;
            int Capacity() => Math.Max(1, Battery("battery_capacity", 600));
            int Percent() => Math.Min(100, Math.Max(0, Battery("battery_initial_percent", 30)));

            switch (key)
            {
                case "healLimit" when Read("damage", out float heal):
                    result = Math.Max(0, -(int)heal);
                    return true;
                case "capacity":
                    result = Capacity();
                    return true;
                case "initial":
                    result = (long)Capacity() * Percent() / 100;
                    return true;
                case "percent":
                    result = Percent();
                    return true;
                case "charge":
                    result = Math.Max(0, Battery("battery_charge_per_second", 50));
                    return true;
                case "lifetime" when Read("hp", out float hp) && Read("attack_interval", out float interval)
                                     && Read("damage", out float decay) && decay > 0:
                    result = (int)((double)hp * interval / decay);
                    return true;
                case "groundLock" when Read("damage", out float damage):
                    result = (float)Math.Floor((int)damage * 0.5f + 0.5f);
                    return true;
                case "largeFlame" when GameParameterResolver.TryGetObjectParameter("dragon_flame", "damage", out float flame):
                    result = (int)flame * 2;
                    return true;
                default:
                    result = 0;
                    return false;
            }
        }
    }
}
