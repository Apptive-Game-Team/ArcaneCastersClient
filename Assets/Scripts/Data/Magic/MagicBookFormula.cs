using System;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace Data.Magic
{
    // DB의 표시 수식은 아래 연산과 수치 참조만 허용한다. 결과는 전투에 사용하지 않는다.
    internal static class MagicBookFormula
    {
        public static bool TryCalculate(CombinedMagicData data, string name, out float value)
        {
            value = 0;
            var formulas = (data.displayStats as JObject)?["calculations"] as JObject;
            if (formulas == null)
                return false;

            // 중첩된 연산과 이름 참조 모두 제한해 순환이나 반복 참조가 UI를 막지 않게 한다.
            int remaining = 128;
            double Evaluate(JToken expression, int depth)
            {
                if (depth > 16 || --remaining < 0 || expression == null)
                    return double.NaN;

                if (expression.Type == JTokenType.Integer || expression.Type == JTokenType.Float)
                    return double.TryParse(expression.ToString(Newtonsoft.Json.Formatting.None),
                        NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                        ? number : double.NaN;

                if (expression.Type == JTokenType.String)
                {
                    string text = (string)expression;
                    var match = MagicBookDetailText.Reference.Match(text);
                    if (!match.Success || match.Length != text.Length)
                        return double.NaN;
                    string target = match.Groups[1].Value;
                    string key = match.Groups[2].Value;
                    if (target == "calc")
                        return Evaluate(formulas[key], depth + 1);
                    return MagicBookDetailText.TryResolve(data, target, key, out float raw)
                        ? raw : double.NaN;
                }

                if (!(expression is JArray args) || args.Count < 2 || args.Count > 4 ||
                    args[0].Type != JTokenType.String)
                    return double.NaN;

                string op = (string)args[0];
                double a = Evaluate(args[1], depth + 1);
                if (op == "fallback" && args.Count == 3)
                    return Finite(a) ? a : Evaluate(args[2], depth + 1);
                if (!Finite(a))
                    return double.NaN;
                if (args.Count == 2)
                {
                    return op switch
                    {
                        "abs" => Math.Abs(a),
                        "floor" => Math.Floor(a),
                        "ceil" => Math.Ceiling(a),
                        "trunc" => Math.Truncate(a),
                        "round" => Math.Floor(a + 0.5),
                        _ => double.NaN
                    };
                }

                double b = Evaluate(args[2], depth + 1);
                if (!Finite(b))
                    return double.NaN;
                if (args.Count == 4)
                {
                    double upper = Evaluate(args[3], depth + 1);
                    return op == "clamp" && Finite(upper) && b <= upper
                        ? Math.Min(upper, Math.Max(b, a)) : double.NaN;
                }

                return op switch
                {
                    "add" => a + b,
                    "sub" => a - b,
                    "mul" => a * b,
                    "div" when b != 0 => a / b,
                    "min" => Math.Min(a, b),
                    "max" => Math.Max(a, b),
                    _ => double.NaN
                };
            }

            double result = Evaluate(formulas[name], 0);
            if (!Finite(result) || Math.Abs(result) > float.MaxValue)
                return false;
            value = (float)result;
            return true;
        }

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
