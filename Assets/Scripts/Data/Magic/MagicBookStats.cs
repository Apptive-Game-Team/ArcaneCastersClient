using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Data.Localization;
using Newtonsoft.Json.Linq;

namespace Data.Magic
{
    internal static class MagicBookStats
    {
        private static string Text(JObject row, string field)
        {
            var token = row?[field];
            return token?.Type == JTokenType.String ? (string)token : null;
        }

        public static async Task<string> BuildAsync(CombinedMagicData data, bool includeMana)
        {
            var layout = data.displayStats as JObject;
            var exclude = layout?["exclude"] as JArray;
            var replace = layout?["replace"] as JObject;
            var rows = new List<string>();
            var units = new Dictionary<string, string>();

            async Task<bool> Add(string key, string value, string unit = null)
            {
                if (string.IsNullOrWhiteSpace(value) || value.Contains("—") || value.Contains("$("))
                    return false;
                string label = await LocaleUtils.GetStringAsync("MagicBook", key);
                if (string.IsNullOrWhiteSpace(label) || label == key)
                    return false;
                if (!string.IsNullOrEmpty(unit))
                {
                    if (!units.TryGetValue(unit, out string suffix))
                    {
                        suffix = await LocaleUtils.GetStringAsync("MagicBook", "unit." + unit);
                        units[unit] = suffix;
                    }
                    if (string.IsNullOrEmpty(suffix) || suffix == "unit." + unit)
                        return false;
                    value += suffix;
                }
                rows.Add($"{label}: {value}");
                return true;
            }

            // 기본 행의 순서를 유지하면서 지정한 속성만 덮어쓴다.
            async Task Stat(string parameter, string label = null, string unit = null, int minimum = 0)
            {
                if (exclude?.Any(item => item.Type == JTokenType.String && (string)item == parameter) == true)
                    return;

                var change = replace?[parameter] as JObject;
                string template = Text(change, "value");
                string original = MagicBookDetailText.TryRead(data, parameter, out float raw) && raw > minimum
                    ? MagicBookDetailText.Format(raw) : null;
                if (change != null)
                {
                    string value = template == null ? original : MagicBookDetailText.Expand(data, template);
                    if (await Add("stat." + (Text(change, "label") ?? label ?? parameter),
                        value, Text(change, "unit") ?? unit))
                        return;
                }

                await Add("stat." + (label ?? parameter), original, unit);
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

            if (layout?["add"] is JArray additions)
            {
                foreach (var entry in additions)
                {
                    if (entry is JObject row && Text(row, "label") is string label &&
                        Text(row, "value") is string template)
                        await Add("stat." + label, MagicBookDetailText.Expand(data, template), Text(row, "unit"));
                }
            }

            return string.Join("\n", rows);
        }
    }
}
