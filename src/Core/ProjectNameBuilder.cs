using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace VideoProjectGenerator.Core
{
    public static class ProjectNameBuilder
    {
        public static string BuildDatePrefix(DateTime date)
        {
            return "Video_" + date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        }

        public static string BuildDefault(DateTime date, string projectName)
        {
            string prefix = BuildDatePrefix(date);
            string part = SanitizeProjectPart(projectName);
            return part.Length == 0 ? prefix : prefix + "_" + part;
        }

        public static string SanitizeProjectPart(string projectName)
        {
            if (projectName == null)
            {
                return "";
            }
            string trimmed = projectName.Trim();
            if (trimmed.Length == 0)
            {
                return "";
            }
            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder builder = new StringBuilder(trimmed.Length);
            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                if (IsInvalidPartChar(c, invalid))
                {
                    builder.Append('_');
                }
                else
                {
                    builder.Append(c);
                }
            }
            return builder.ToString().TrimEnd(' ', '.');
        }

        private static bool IsInvalidPartChar(char c, char[] pathInvalidChars)
        {
            if (c < 32 || c == 127)
            {
                return true;
            }
            if (c == '<' || c == '>' || c == ':' || c == '"' || c == '/' || c == '\\' || c == '|' || c == '?' || c == '*')
            {
                return true;
            }
            return Array.IndexOf(pathInvalidChars, c) >= 0;
        }
    }
}
