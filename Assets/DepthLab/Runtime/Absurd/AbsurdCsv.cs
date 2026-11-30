using System;
using System.Globalization;
using System.Text;

namespace DepthLab.Absurd
{
    /// <summary>RFC 4180 cells and allocation-free number formatting for the telemetry writer.</summary>
    public static class AbsurdCsv
    {
        private static readonly char[] Special = { ',', '"', '\n', '\r' };

        public static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.IndexOfAny(Special) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        public static string Num(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return string.Empty;
            return value.ToString("F3", CultureInfo.InvariantCulture);
        }

        public static void AppendEscaped(StringBuilder builder, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            if (value.IndexOfAny(Special) < 0)
            {
                builder.Append(value);
                return;
            }
            builder.Append('"');
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] == '"') builder.Append('"');
                builder.Append(value[i]);
            }
            builder.Append('"');
        }

        /// <summary>Three decimals, invariant, never "-0.000"; NaN and infinity become an empty cell. No allocation.</summary>
        public static void AppendFixed3(StringBuilder builder, float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return;
            double scaled = Math.Round(Math.Abs((double)value) * 1000.0, MidpointRounding.AwayFromZero);
            if (scaled > 9e11) scaled = 9e11;
            long units = (long)scaled;
            if (value < 0f && units != 0) builder.Append('-');
            AppendDigits(builder, units / 1000);
            builder.Append('.');
            long fraction = units % 1000;
            builder.Append((char)('0' + fraction / 100));
            builder.Append((char)('0' + fraction / 10 % 10));
            builder.Append((char)('0' + fraction % 10));
        }

        public static void AppendInt(StringBuilder builder, long value)
        {
            if (value < 0)
            {
                builder.Append('-');
                value = value == long.MinValue ? long.MaxValue : -value;
            }
            AppendDigits(builder, value);
        }

        private static void AppendDigits(StringBuilder builder, long value)
        {
            long divisor = 1;
            while (value / divisor >= 10) divisor *= 10;
            for (; divisor > 0; divisor /= 10)
                builder.Append((char)('0' + value / divisor % 10));
        }

        /// <summary>Keeps [A-Za-z0-9_-], at most 32 characters, so a participant id is always a safe file name.</summary>
        public static string SanitizeFileToken(string value)
        {
            if (string.IsNullOrEmpty(value)) return "P00";
            StringBuilder builder = new StringBuilder(Math.Min(value.Length, 32));
            foreach (char c in value)
            {
                if (builder.Length >= 32) break;
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
                    builder.Append(c);
            }
            return builder.Length == 0 ? "P00" : builder.ToString();
        }
    }
}
