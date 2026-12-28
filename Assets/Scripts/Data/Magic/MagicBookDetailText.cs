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

        internal static readonly Regex Reference = new Regex(@"\$\(([a-zA-Z0-9_]+):([a-zA-Z0-9_]+)\)");

        internal static string Format(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        internal static bool TryRead(CombinedMagicData data, string parameter, out float value)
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

        internal static bool TryResolve(CombinedMagicData data, string target, string key, out float value)
        {
            return target switch
            {
                "self" => TryRead(data, key, out value),
                "calc" => MagicBookFormula.TryCalculate(data, key, out value),
                _ => GameParameterResolver.TryGetObjectParameter(target, key, out value)
            };
        }

        internal static string Expand(CombinedMagicData data, string text)
        {
            return Reference.Replace(text, match =>
            {
                string target = match.Groups[1].Value;
                string parameter = match.Groups[2].Value;
                return TryResolve(data, target, parameter, out float value) ? Format(value) : "—";
            });
        }

        public static Task<string> GetStatsAsync(CombinedMagicData data, bool includeMana = false) =>
            MagicBookStats.BuildAsync(data, includeMana);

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
