using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Data.GameConfig;
using Data.Localization;

namespace Data.Magic
{
    /// <summary>
    /// 도감과 다른 화면이 동일한 마법 상세 문구를 표시하도록 만든다.
    /// </summary>
    public static class MagicBookDetailText
    {
        public static async Task<string> BuildAsync(CombinedMagicData data, bool compactStats = false)
        {
            if (data == null)
            {
                return string.Empty;
            }

            string stats = await GetStatsAsync(data, includeMana: true);
            if (compactStats)
            {
                stats = CompactStats(stats);
            }

            string description = await GetDescriptionAsync(data);
            return Combine(stats, description);
        }

        private static readonly Regex Reference = new Regex(@"\$\(([a-zA-Z0-9_]+):([a-zA-Z0-9_]+)\)");

        private static string Format(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        private static bool TryRead(CombinedMagicData data, string parameter, out float value)
        {
            if (parameter == "mana_cost")
            {
                value = CardManaCost.Of(data);
                return true;
            }

            // 같은 magic_id를 쓰는 소환물이 있으면 마법 자체의 값을 먼저 찾는다.
            return GameParameterResolver.TryGetObjectParameter(data.serverName, parameter, out value)
                || GameParameterResolver.TryGetMagicParameter(data, parameter, out value);
        }

        internal static string Expand(CombinedMagicData data, string text)
        {
            return Reference.Replace(text, match =>
            {
                string target = match.Groups[1].Value;
                string parameter = match.Groups[2].Value;
                float value;
                bool found = target == "self"
                    ? TryRead(data, parameter, out value)
                    : GameParameterResolver.TryGetObjectParameter(target, parameter, out value);
                return found ? Format(value) : "—";
            });
        }

        public static async Task<string> GetStatsAsync(CombinedMagicData data, bool includeMana = false)
        {
            var rows = new List<string>();
            async Task Add(string key, float value)
            {
                string label = await LocaleUtils.GetStringAsync("MagicBook", key);
                if (!string.IsNullOrWhiteSpace(label) && label != key)
                    rows.Add($"{label}: {Format(value)}");
            }

            async Task Stat(string parameter, string label = null, int minimum = 0)
            {
                if (TryRead(data, parameter, out float value) && value > minimum)
                    await Add("stat." + (label ?? parameter), value);
            }

            if (includeMana)
                await Add("filter.manaCost", CardManaCost.Of(data));

            bool unit = data.castKind == MagicCastKind.Unit;
            bool building = data.castKind == MagicCastKind.Building;
            await Stat("hp");
            if (data.serverName == "tidal_warhead")
            {
                if (TryRead(data, "damage", out float damage))
                {
                    await Add("stat.airLock", damage);
                    // TidalWarheadProjectile은 지상 표적을 추적하면 절반으로 줄이고 Java 방식으로 반올림한다.
                    await Add("stat.groundLock", (float)Math.Floor(damage * 0.5f + 0.5f));
                }
                await Stat("radius", "blastRadius");
            }
            else
            {
                await Stat("damage", unit || building ? "attackDamage" : "damage");
                if (data.castKind == MagicCastKind.Explosion)
                    await Stat("radius", "effectRadius");
            }

            if (data.serverName != "tower")
                await Stat("duration");
            await Stat("attack_range");
            await Stat("attack_interval", data.serverName == "meteor_shower" ? "meteorInterval" : "attack_interval");
            if (unit)
                await Stat("speed");
            if (unit || building)
                await Stat("quantity", "summons", 1);
            if (data.serverName == "meteor_shower")
                await Stat("count", "meteors");
            if (data.serverName == "vine_toss")
                await Stat("vine_count");

            return string.Join("\n", rows);
        }

        private static string CompactStats(string stats)
        {
            if (string.IsNullOrWhiteSpace(stats))
            {
                return string.Empty;
            }

            string[] blocks = stats.Split(new[] { "\n\n" }, StringSplitOptions.None);
            for (int blockIndex = 0; blockIndex < blocks.Length; blockIndex++)
            {
                string[] lines = blocks[blockIndex].Split('\n');
                var rows = new List<string>((lines.Length + 1) / 2);
                for (int lineIndex = 0; lineIndex < lines.Length; lineIndex += 2)
                {
                    rows.Add(lineIndex + 1 < lines.Length
                        ? $"{lines[lineIndex]}\t{lines[lineIndex + 1]}"
                        : lines[lineIndex]);
                }

                blocks[blockIndex] = string.Join("\n", rows);
            }

            return string.Join("\n\n", blocks);
        }

        public static string Combine(string stats, string description)
        {
            if (string.IsNullOrWhiteSpace(stats))
            {
                return description ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                return stats;
            }

            return $"{stats}\n\n{description}";
        }

        /// <summary>
        /// MagicBook 표는 마법의 snake_case 이름 하나로만 키를 잡는다.
        /// 모든 마법이 설명을 갖는 것은 아니므로 없으면 빈 문자열이다.
        /// </summary>
        public static async Task<string> GetDescriptionAsync(CombinedMagicData data)
        {
            string key = data.textLocalizationKey;
            if (string.IsNullOrWhiteSpace(key))
            {
                return string.Empty;
            }

            string description = await LocaleUtils.GetStringAsync("MagicBook", key);
            return !string.IsNullOrWhiteSpace(description) && description != key
                ? Expand(data, description)
                : string.Empty;
        }
    }
}
