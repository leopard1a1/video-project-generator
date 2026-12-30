using System;
using System.Collections.Generic;
using System.IO;

namespace VideoProjectGenerator.Core
{
    public static class PathRules
    {
        private static readonly string[] ReservedNames = new string[]
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        public static bool IsValidSegment(string segment, out string error)
        {
            error = "";
            if (segment == null || segment.Length == 0)
            {
                error = "名称不能为空。";
                return false;
            }
            if (segment == "." || segment == "..")
            {
                error = "名称不能是 . 或 ..。";
                return false;
            }
            if (segment.Length > 255)
            {
                error = "名称过长（最多 255 个字符）。";
                return false;
            }
            if (segment[segment.Length - 1] == '.' || segment[segment.Length - 1] == ' ')
            {
                error = "名称不能以点或空格结尾。";
                return false;
            }
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < segment.Length; i++)
            {
                char c = segment[i];
                if (c < 32 || c == 127)
                {
                    error = "名称不能包含控制字符。";
                    return false;
                }
                if (Array.IndexOf(invalid, c) >= 0 || c == '\\' || c == '/')
                {
                    error = "名称不能包含 / \\ : * ? \" < > | 等非法文件名字符。";
                    return false;
                }
            }
            string first = segment;
            int dot = first.IndexOf('.');
            if (dot >= 0)
            {
                first = first.Substring(0, dot);
            }
            first = first.TrimEnd(' ');
            for (int i = 0; i < ReservedNames.Length; i++)
            {
                if (string.Equals(first, ReservedNames[i], StringComparison.OrdinalIgnoreCase))
                {
                    error = "名称不能使用 Windows 保留设备名（如 CON、NUL、COM1）。";
                    return false;
                }
            }
            return true;
        }

        public static bool IsValidProjectName(string name, out string error)
        {
            error = "";
            if (name == null)
            {
                error = "工程名称不能为空。";
                return false;
            }
            if (name.Length != name.Trim().Length)
            {
                error = "工程名称不能以空白开头或结尾。";
                return false;
            }
            if (name.IndexOf('\\') >= 0 || name.IndexOf('/') >= 0)
            {
                error = "工程名称不能包含路径分隔符 / 或 \\。";
                return false;
            }
            return IsValidSegment(name, out error);
        }

        public static bool IsValidProjectNameText(string name, out string error)
        {
            string trimmed = (name ?? "").Trim();
            return IsValidProjectName(trimmed, out error);
        }

        public static string NormalizeRelativePath(string path)
        {
            return TemplateNormalizer.NormalizeRelativePath(path);
        }
    }

    public static class TemplateValidator
    {
        public static List<string> Validate(TemplateDefinition template)
        {
            List<string> errors = new List<string>();
            if (template == null)
            {
                errors.Add("模板定义为空。");
                return errors;
            }
            if (template.SchemaVersion > TemplateConstants.SchemaVersion)
            {
                errors.Add("模板格式版本比当前程序支持的新，无法读取。");
            }
            ValidateRequired(template.Name, "模板名称", 80, errors);
            if (!string.IsNullOrEmpty(template.Name))
            {
                if (template.Name.IndexOf('/') >= 0 || template.Name.IndexOf('\\') >= 0 || template.Name.IndexOf('\n') >= 0 || template.Name.IndexOf('\r') >= 0)
                {
                    errors.Add("模板名称不能包含斜杠或换行。");
                }
            }
            ValidateRequired(template.Title, "文档标题", 120, errors);
            ValidateRequired(template.ReadmeDescription, "说明文件自身用途", 1000, errors);

            if (template.ActiveFolders == null || template.ActiveFolders.Count == 0)
            {
                errors.Add("至少需要一个当前启用的文件夹。");
            }
            Dictionary<string, bool> seenFolders = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            if (template.ActiveFolders != null)
            {
                for (int i = 0; i < template.ActiveFolders.Count; i++)
                {
                    FolderSpec folder = template.ActiveFolders[i];
                    string label = "当前文件夹第 " + (i + 1) + " 项";
                    if (folder == null)
                    {
                        errors.Add(label + "为空。");
                        continue;
                    }
                    ValidatePath(folder.Path, label, errors);
                    if (string.IsNullOrEmpty(folder.Description) || folder.Description.Trim().Length == 0)
                    {
                        errors.Add(label + "（" + (folder.Path ?? "") + "）缺少用途描述。");
                    }
                    string key = folder.Path ?? "";
                    if (key.Length > 0)
                    {
                        if (seenFolders.ContainsKey(key))
                        {
                            errors.Add("当前文件夹重复：" + key + "。");
                        }
                        else
                        {
                            seenFolders.Add(key, true);
                        }
                        if (string.Equals(key, TemplateConstants.ReadmeFileName, StringComparison.OrdinalIgnoreCase))
                        {
                            errors.Add("文件夹路径不能使用说明文件名：" + TemplateConstants.ReadmeFileName + "。");
                        }
                    }
                }
            }

            if (template.ActiveFolders != null)
            {
                for (int i = 0; i < template.ActiveFolders.Count; i++)
                {
                    FolderSpec folder = template.ActiveFolders[i];
                    if (folder == null || string.IsNullOrEmpty(folder.Path))
                    {
                        continue;
                    }
                    int slash = folder.Path.LastIndexOf('/');
                    if (slash > 0)
                    {
                        string parent = folder.Path.Substring(0, slash);
                        if (!seenFolders.ContainsKey(parent))
                        {
                            errors.Add("多级文件夹必须同时列出其上级目录：" + folder.Path + " 缺少 " + parent + "。");
                        }
                    }
                }
            }

            if (template.FutureFolders != null)
            {
                Dictionary<string, bool> seenFuture = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < template.FutureFolders.Count; i++)
                {
                    FutureFolderSpec future = template.FutureFolders[i];
                    string label = "未来扩展第 " + (i + 1) + " 项";
                    if (future == null)
                    {
                        errors.Add(label + "为空。");
                        continue;
                    }
                    ValidatePath(future.Name, label, errors);
                    if (string.IsNullOrEmpty(future.Description))
                    {
                        errors.Add(label + "（" + (future.Name ?? "") + "）缺少用途描述。");
                    }
                    if (string.IsNullOrEmpty(future.When))
                    {
                        errors.Add(label + "（" + (future.Name ?? "") + "）缺少何时添加的说明。");
                    }
                    string key = future.Name ?? "";
                    if (key.Length > 0)
                    {
                        if (seenFuture.ContainsKey(key))
                        {
                            errors.Add("未来扩展目录重复：" + key + "。");
                        }
                        else
                        {
                            seenFuture.Add(key, true);
                        }
                        if (seenFolders.ContainsKey(key))
                        {
                            errors.Add("未来扩展目录与当前启用文件夹重名：" + key + "。");
                        }
                    }
                }
            }

            if (template.Intro != null)
            {
                for (int i = 0; i < template.Intro.Count; i++)
                {
                    if (string.IsNullOrEmpty(template.Intro[i]))
                    {
                        errors.Add("简介第 " + (i + 1) + " 段为空。");
                    }
                }
            }
            ValidateItems(template.AdditionalNotes, "补充约定", errors);
            ValidateItems(template.Conventions, "使用和整理约定", errors);
            ValidateItems(template.Maintenance, "维护约定", errors);
            return errors;
        }

        private static void ValidateRequired(string value, string label, int maxLength, List<string> errors)
        {
            if (value == null || value.Trim().Length == 0)
            {
                errors.Add(label + "不能为空。");
            }
            else if (value.Length > maxLength)
            {
                errors.Add(label + "过长（最多 " + maxLength + " 个字符）。");
            }
        }

        private static void ValidateItems(List<string> values, string label, List<string> errors)
        {
            if (values == null)
            {
                return;
            }
            for (int i = 0; i < values.Count; i++)
            {
                if (string.IsNullOrEmpty(values[i]) || values[i].Trim().Length == 0)
                {
                    errors.Add(label + "第 " + (i + 1) + " 条为空。");
                }
            }
        }

        private static void ValidatePath(string path, string label, List<string> errors)
        {
            if (string.IsNullOrEmpty(path))
            {
                errors.Add(label + "的路径不能为空。");
                return;
            }
            if (path.Length > 220)
            {
                errors.Add(label + "的路径过长。");
            }
            if (path.StartsWith("/", StringComparison.Ordinal) || path.EndsWith("/", StringComparison.Ordinal))
            {
                errors.Add(label + "的路径必须是相对路径且不能以斜杠开头或结尾：" + path);
            }
            if (path.IndexOf(':') >= 0)
            {
                errors.Add(label + "的路径不能包含盘符或冒号：" + path);
            }
            string[] segments = path.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                string segmentError;
                if (!PathRules.IsValidSegment(segments[i], out segmentError))
                {
                    errors.Add(label + "（" + path + "）的路径片段无效：" + segmentError);
                }
            }
        }
    }
}
