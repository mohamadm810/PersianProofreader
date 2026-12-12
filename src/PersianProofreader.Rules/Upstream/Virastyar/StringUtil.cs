using System;
using System.Text;

namespace SCICT.NLP.Utility
{
    /// <summary>Minimal compatibility helper for the upstream Virastyar PersianCharFilter.</summary>
    internal static class StringUtil
    {
        public static string StringFromCodes(params int[] charCodes)
        {
            var builder = new StringBuilder(charCodes.Length);
            foreach (int code in charCodes) builder.Append(Convert.ToChar(code));
            return builder.ToString();
        }
    }
}
