using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace VideoProjectGenerator.Core
{
    public sealed class TemplateDirectoryInspection
    {
        public string DirectoryPath { get; set; }
        public bool DirectoryAvailable { get; set; }
        public bool ReadmeAvailable { get; set; }
        public string Error { get; set; }
        public TemplateParseResult ParseResult { get; set; }
        public List<string> ActualFolders { get; set; }
        public List<string> ExtraFiles { get; set; }
        public List<string> MissingInReadme { get; set; }
        public List<string> MissingOnDisk { get; set; }
        public List<string> Notes { get; set; }
        public bool IsConsistent
        {
            get
            {
                return DirectoryAvailable && ReadmeAvailable && ParseResult != null && ParseResult.Success
                    && MissingInReadme.Count == 0 && MissingOnDisk.Count == 0;
            }
        }

        public TemplateDirectoryInspection()
        {
            ActualFolders = new List<string>();
            ExtraFiles = new List<string>();
            MissingInReadme = new List<string>();
            MissingOnDisk = new List<string>();
            Notes = new List<string>();
            ParseResult = new TemplateParseResult();
        }
    }

    public static class TemplateDirectoryInspector
    {
        public static TemplateDirectoryInspection Inspect(string directoryPath)
        {
            TemplateDirectoryInspection inspection = new TemplateDirectoryInspection();
            inspection.DirectoryPath = directoryPath ?? "";
            if (string.IsNullOrEmpty(inspection.DirectoryPath) || !Directory.Exists(inspection.DirectoryPath))
            {
                inspection.Error = string.IsNullOrEmpty(inspection.DirectoryPath)
                    ? "尚未关联样板目录。"
                    : "样板目录不存在或不可访问：" + inspection.DirectoryPath;
                return inspection;
            }
            string root;
            try
            {
                root = Path.GetFullPath(inspection.DirectoryPath);
            }
            catch (Exception ex)
            {
                inspection.Error = "样板目录路径无效：" + ex.Message;
                return inspection;
            }
            inspection.DirectoryPath = root;
            inspection.DirectoryAvailable = true;
            try
            {
                ScanFolders(root, inspection);
                ScanExtraFiles(root, inspection);
            }
            catch (Exception ex)
            {
                inspection.DirectoryAvailable = false;
                inspection.Error = "扫描样板目录失败：" + ex.Message;
                return inspection;
            }
            string readmePath = Path.Combine(root, TemplateConstants.ReadmeFileName);
            if (!File.Exists(readmePath))
            {
                inspection.Error = "样板目录中没有 " + TemplateConstants.ReadmeFileName + "。";
                return inspection;
            }
            inspection.ReadmeAvailable = true;
            string text;
            try
            {
                text = File.ReadAllText(readmePath, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                inspection.Error = "读取说明.md 失败：" + ex.Message;
                return inspection;
            }
            inspection.ParseResult = MarkdownTemplateCodec.Parse(text);
            if (!inspection.ParseResult.Success)
            {
                inspection.Error = "说明.md 无法解析：" + string.Join("；", inspection.ParseResult.Errors.ToArray());
                return inspection;
            }
            Dictionary<string, bool> actual = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (string folder in inspection.ActualFolders)
            {
                actual[folder] = true;
            }
            Dictionary<string, bool> described = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (FolderSpec folder in inspection.ParseResult.Template.ActiveFolders)
            {
                described[folder.Path] = true;
                if (!actual.ContainsKey(folder.Path))
                {
                    inspection.MissingOnDisk.Add(folder.Path);
                }
            }
            foreach (string folder in inspection.ActualFolders)
            {
                if (!described.ContainsKey(folder))
                {
                    inspection.MissingInReadme.Add(folder);
                }
            }
            inspection.MissingInReadme.Sort(StringComparer.OrdinalIgnoreCase);
            inspection.MissingOnDisk.Sort(StringComparer.OrdinalIgnoreCase);
            return inspection;
        }

        private static void ScanFolders(string root, TemplateDirectoryInspection inspection)
        {
            string[] first;
            try
            {
                first = Directory.GetDirectories(root);
            }
            catch (Exception ex)
            {
                throw new IOException("读取目录失败：" + ex.Message, ex);
            }
            Stack<KeyValuePair<string, string>> pending = new Stack<KeyValuePair<string, string>>();
            for (int i = first.Length - 1; i >= 0; i--)
            {
                pending.Push(new KeyValuePair<string, string>(first[i], ""));
            }
            while (pending.Count > 0)
            {
                KeyValuePair<string, string> item = pending.Pop();
                string full = item.Key;
                string relative = item.Value.Length == 0 ? Path.GetFileName(full) : item.Value + "/" + Path.GetFileName(full);
                FileAttributes attributes;
                try
                {
                    attributes = File.GetAttributes(full);
                }
                catch (Exception ex)
                {
                    inspection.Notes.Add("无法读取文件夹属性，已跳过：" + relative + "（" + ex.Message + "）");
                    continue;
                }
                if ((attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint)
                {
                    inspection.Notes.Add("发现重解析点（符号链接或目录联接），程序不会跟随或删除：" + relative);
                    continue;
                }
                inspection.ActualFolders.Add(relative);
                string[] children = Directory.GetDirectories(full);
                for (int i = children.Length - 1; i >= 0; i--)
                {
                    pending.Push(new KeyValuePair<string, string>(children[i], relative));
                }
            }
            inspection.ActualFolders.Sort(StringComparer.OrdinalIgnoreCase);
        }

        private static void ScanExtraFiles(string root, TemplateDirectoryInspection inspection)
        {
            string readmePath = Path.Combine(root, TemplateConstants.ReadmeFileName);
            Stack<KeyValuePair<string, string>> pending = new Stack<KeyValuePair<string, string>>();
            pending.Push(new KeyValuePair<string, string>(root, ""));
            while (pending.Count > 0)
            {
                KeyValuePair<string, string> item = pending.Pop();
                string[] files;
                try
                {
                    files = Directory.GetFiles(item.Key);
                }
                catch (Exception ex)
                {
                    inspection.Notes.Add("无法读取目录中的文件：" + (item.Value.Length == 0 ? "根目录" : item.Value) + "（" + ex.Message + "）");
                    continue;
                }
                for (int i = 0; i < files.Length; i++)
                {
                    if (string.Equals(files[i], readmePath, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    string relative = item.Value.Length == 0 ? Path.GetFileName(files[i]) : item.Value + "/" + Path.GetFileName(files[i]);
                    inspection.ExtraFiles.Add(relative);
                }
                string[] children = Directory.GetDirectories(item.Key);
                for (int i = 0; i < children.Length; i++)
                {
                    FileAttributes attributes;
                    try
                    {
                        attributes = File.GetAttributes(children[i]);
                    }
                    catch
                    {
                        continue;
                    }
                    if ((attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint)
                    {
                        continue;
                    }
                    string relative = item.Value.Length == 0 ? Path.GetFileName(children[i]) : item.Value + "/" + Path.GetFileName(children[i]);
                    pending.Push(new KeyValuePair<string, string>(children[i], relative));
                }
            }
            inspection.ExtraFiles.Sort(StringComparer.OrdinalIgnoreCase);
        }

        public static TemplateDefinition BuildDirectoryAuthoritativeModel(TemplateDirectoryInspection inspection)
        {
            if (inspection == null || inspection.ParseResult == null || inspection.ParseResult.Template == null)
            {
                return null;
            }
            TemplateDefinition draft = inspection.ParseResult.Template.Clone();
            Dictionary<string, string> descriptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (FolderSpec folder in draft.ActiveFolders)
            {
                descriptions[folder.Path] = folder.Description;
            }
            Dictionary<string, string> actualByKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string actual in inspection.ActualFolders)
            {
                actualByKey[actual] = actual;
            }
            List<FolderSpec> active = new List<FolderSpec>();
            Dictionary<string, bool> added = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (FolderSpec described in draft.ActiveFolders)
            {
                string actualPath;
                if (actualByKey.TryGetValue(described.Path, out actualPath) && !added.ContainsKey(actualPath))
                {
                    FolderSpec copy = new FolderSpec();
                    copy.Path = actualPath;
                    copy.Description = descriptions[described.Path];
                    active.Add(copy);
                    added[actualPath] = true;
                }
            }
            List<string> extras = new List<string>();
            foreach (string actual in inspection.ActualFolders)
            {
                if (!added.ContainsKey(actual))
                {
                    extras.Add(actual);
                }
            }
            extras.Sort(delegate(string left, string right)
            {
                int depth = Depth(left).CompareTo(Depth(right));
                if (depth != 0)
                {
                    return depth;
                }
                return StringComparer.OrdinalIgnoreCase.Compare(left, right);
            });
            foreach (string actual in extras)
            {
                FolderSpec copy = new FolderSpec();
                copy.Path = actual;
                string description;
                if (descriptions.TryGetValue(actual, out description))
                {
                    copy.Description = description;
                }
                else
                {
                    copy.Description = "";
                }
                active.Add(copy);
            }
            draft.ActiveFolders = active;
            TemplateNormalizer.Normalize(draft);
            return draft;
        }

        private static int Depth(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return 0;
            }
            int count = 1;
            for (int i = 0; i < path.Length; i++)
            {
                if (path[i] == '/')
                {
                    count++;
                }
            }
            return count;
        }
    }
}
