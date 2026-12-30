using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace VideoProjectGenerator.Core
{
    public enum SyncKind
    {
        Unlinked,
        DirectoryUnavailable,
        DirectoryUnreadable,
        Inconsistent,
        Consistent,
        AppChanged,
        DirectoryChanged,
        Conflict,
        BothChangedSame
    }

    public sealed class SyncEvaluation
    {
        public SyncKind Kind { get; set; }
        public string Summary { get; set; }
        public List<string> Details { get; set; }
        public TemplateDirectoryInspection Inspection { get; set; }

        public SyncEvaluation()
        {
            Details = new List<string>();
        }
    }

    public sealed class SyncApplyResult
    {
        public bool Success { get; set; }
        public string Error { get; set; }
        public string BackupPath { get; set; }
        public List<string> Applied { get; set; }

        public SyncApplyResult()
        {
            Applied = new List<string>();
        }
    }

    public static class TemplateComparer
    {
        public static bool AreEquivalent(TemplateDefinition left, TemplateDefinition right)
        {
            if (left == null || right == null)
            {
                return left == right;
            }
            TemplateDefinition a = left.Clone();
            TemplateDefinition b = right.Clone();
            TemplateNormalizer.Normalize(a);
            TemplateNormalizer.Normalize(b);
            return string.Equals(JsonCodec.Serialize<TemplateDefinition>(a, false), JsonCodec.Serialize<TemplateDefinition>(b, false), StringComparison.Ordinal);
        }
    }

    public static class TemplateDiffBuilder
    {
        public static List<string> DescribeChanges(TemplateDefinition before, TemplateDefinition after)
        {
            List<string> lines = new List<string>();
            TemplateDefinition a = before == null ? TemplateDefinition.CreateEmpty() : before.Clone();
            TemplateDefinition b = after == null ? TemplateDefinition.CreateEmpty() : after.Clone();
            TemplateNormalizer.Normalize(a);
            TemplateNormalizer.Normalize(b);
            if (!string.Equals(a.Name, b.Name, StringComparison.Ordinal))
            {
                lines.Add("~ 模板名称：" + a.Name + " → " + b.Name);
            }
            if (!string.Equals(a.Title, b.Title, StringComparison.Ordinal))
            {
                lines.Add("~ 文档标题：" + a.Title + " → " + b.Title);
            }
            DiffStringList(lines, "简介", a.Intro, b.Intro);
            DiffFolders(lines, a, b);
            if (!string.Equals(a.ReadmeDescription, b.ReadmeDescription, StringComparison.Ordinal))
            {
                lines.Add("~ 说明文件自身用途：修改");
            }
            DiffStringList(lines, "补充约定", a.AdditionalNotes, b.AdditionalNotes);
            DiffStringList(lines, "使用和整理约定", a.Conventions, b.Conventions);
            DiffFuture(lines, a.FutureFolders, b.FutureFolders);
            DiffStringList(lines, "维护约定", a.Maintenance, b.Maintenance);
            if (!string.Equals(a.ManualBefore, b.ManualBefore, StringComparison.Ordinal))
            {
                lines.Add("~ 受管区块前的手工正文：修改");
            }
            if (!string.Equals(a.ManualAfter, b.ManualAfter, StringComparison.Ordinal))
            {
                lines.Add("~ 受管区块后的手工正文：修改");
            }
            return lines;
        }

        private static void DiffFolders(List<string> lines, TemplateDefinition a, TemplateDefinition b)
        {
            Dictionary<string, string> left = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> right = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (FolderSpec folder in a.ActiveFolders)
            {
                left[folder.Path] = folder.Description;
            }
            foreach (FolderSpec folder in b.ActiveFolders)
            {
                right[folder.Path] = folder.Description;
            }
            foreach (FolderSpec folder in a.ActiveFolders)
            {
                if (!right.ContainsKey(folder.Path))
                {
                    lines.Add("- 当前文件夹：" + folder.Path + "/");
                }
            }
            foreach (FolderSpec folder in b.ActiveFolders)
            {
                string oldDescription;
                if (!left.TryGetValue(folder.Path, out oldDescription))
                {
                    lines.Add("+ 当前文件夹：" + folder.Path + "/（" + folder.Description + "）");
                }
                else if (!string.Equals(oldDescription, folder.Description, StringComparison.Ordinal))
                {
                    lines.Add("~ 当前文件夹用途：" + folder.Path + "/：" + Shorten(oldDescription) + " → " + Shorten(folder.Description));
                }
            }
            List<string> leftOrder = new List<string>();
            List<string> rightOrder = new List<string>();
            foreach (FolderSpec folder in a.ActiveFolders)
            {
                leftOrder.Add(folder.Path.ToLowerInvariant());
            }
            foreach (FolderSpec folder in b.ActiveFolders)
            {
                rightOrder.Add(folder.Path.ToLowerInvariant());
            }
            bool sameSet = leftOrder.Count == rightOrder.Count;
            if (sameSet)
            {
                foreach (string path in leftOrder)
                {
                    if (!rightOrder.Contains(path))
                    {
                        sameSet = false;
                        break;
                    }
                }
            }
            if (sameSet && string.Join("|", leftOrder.ToArray()) != string.Join("|", rightOrder.ToArray()))
            {
                lines.Add("~ 当前文件夹顺序发生变化");
            }
        }

        private static void DiffFuture(List<string> lines, List<FutureFolderSpec> a, List<FutureFolderSpec> b)
        {
            Dictionary<string, string> left = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> right = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (FutureFolderSpec item in a)
            {
                left[item.Name] = item.Description + "\u0001" + item.When;
            }
            foreach (FutureFolderSpec item in b)
            {
                right[item.Name] = item.Description + "\u0001" + item.When;
            }
            foreach (FutureFolderSpec item in a)
            {
                if (!right.ContainsKey(item.Name))
                {
                    lines.Add("- 未来扩展：" + item.Name + "/");
                }
            }
            foreach (FutureFolderSpec item in b)
            {
                string oldValue;
                string newValue = item.Description + "\u0001" + item.When;
                if (!left.TryGetValue(item.Name, out oldValue))
                {
                    lines.Add("+ 未来扩展：" + item.Name + "/（" + item.Description + "）");
                }
                else if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
                {
                    lines.Add("~ 未来扩展项：" + item.Name + "/");
                }
            }
        }

        private static void DiffStringList(List<string> lines, string label, List<string> a, List<string> b)
        {
            List<string> left = new List<string>(a ?? new List<string>());
            List<string> right = new List<string>(b ?? new List<string>());
            for (int i = left.Count - 1; i >= 0; i--)
            {
                if (right.Contains(left[i]))
                {
                    continue;
                }
                lines.Add("- " + label + "：" + Shorten(left[i]));
            }
            for (int i = 0; i < right.Count; i++)
            {
                if (!left.Contains(right[i]))
                {
                    lines.Add("+ " + label + "：" + Shorten(right[i]));
                }
            }
            if (left.Count == right.Count)
            {
                bool sameSet = true;
                for (int i = 0; i < left.Count; i++)
                {
                    if (!right.Contains(left[i]))
                    {
                        sameSet = false;
                        break;
                    }
                    if (i < right.Count && !string.Equals(left[i], right[i], StringComparison.Ordinal))
                    {
                        sameSet = false;
                        break;
                    }
                }
                if (!sameSet && AllShared(left, right))
                {
                    lines.Add("~ " + label + "：顺序发生变化");
                }
            }
        }

        private static bool AllShared(List<string> left, List<string> right)
        {
            foreach (string item in left)
            {
                if (!right.Contains(item))
                {
                    return false;
                }
            }
            foreach (string item in right)
            {
                if (!left.Contains(item))
                {
                    return false;
                }
            }
            return true;
        }

        private static string Shorten(string text)
        {
            if (text == null)
            {
                return "";
            }
            return text.Length <= 90 ? text : text.Substring(0, 87) + "...";
        }
    }

    public static class TemplateSyncService
    {
        public static SyncEvaluation Evaluate(AppState state)
        {
            SyncEvaluation evaluation = new SyncEvaluation();
            if (state == null || string.IsNullOrEmpty(state.TemplateDirectory))
            {
                evaluation.Kind = SyncKind.Unlinked;
                evaluation.Summary = "尚未关联样板目录，不影响使用程序模板创建工程。";
                return evaluation;
            }
            TemplateDirectoryInspection inspection = TemplateDirectoryInspector.Inspect(state.TemplateDirectory);
            evaluation.Inspection = inspection;
            if (!inspection.DirectoryAvailable)
            {
                evaluation.Kind = SyncKind.DirectoryUnavailable;
                evaluation.Summary = inspection.Error ?? "样板目录不可用。";
                return evaluation;
            }
            if (!inspection.ReadmeAvailable || inspection.ParseResult == null || !inspection.ParseResult.Success)
            {
                evaluation.Kind = SyncKind.DirectoryUnreadable;
                evaluation.Summary = inspection.Error ?? "说明.md 无法读取或缺少受管区块标记。";
                return evaluation;
            }
            evaluation.Details.AddRange(inspection.Notes);
            if (!inspection.IsConsistent)
            {
                evaluation.Kind = SyncKind.Inconsistent;
                evaluation.Summary = "样板目录的实际文件夹与说明.md 的作用表不一致，需要确认处理方向。";
                foreach (string folder in inspection.MissingInReadme)
                {
                    evaluation.Details.Add("目录中存在但说明表未列出：" + folder + "/");
                }
                foreach (string folder in inspection.MissingOnDisk)
                {
                    evaluation.Details.Add("说明表列出但目录中不存在：" + folder + "/");
                }
                return evaluation;
            }
            TemplateDefinition app = state.ActiveTemplate;
            TemplateDefinition baseline = state.Baseline ?? TemplateDefinition.CreateEmpty();
            TemplateDefinition external = inspection.ParseResult.Template;
            bool appChanged = !TemplateComparer.AreEquivalent(app, baseline);
            bool directoryChanged = !TemplateComparer.AreEquivalent(external, baseline);
            if (!appChanged && !directoryChanged)
            {
                evaluation.Kind = SyncKind.Consistent;
                evaluation.Summary = "程序模板与样板目录一致。";
            }
            else if (appChanged && !directoryChanged)
            {
                evaluation.Kind = SyncKind.AppChanged;
                evaluation.Summary = "程序侧模板有修改。预览后可应用到样板目录。";
            }
            else if (!appChanged && directoryChanged)
            {
                evaluation.Kind = SyncKind.DirectoryChanged;
                evaluation.Summary = "样板目录有修改。预览后可导入到程序模板。";
            }
            else if (TemplateComparer.AreEquivalent(app, external))
            {
                evaluation.Kind = SyncKind.BothChangedSame;
                evaluation.Summary = "两侧都有修改但内容已经一致，可以安全更新同步基线。";
            }
            else
            {
                evaluation.Kind = SyncKind.Conflict;
                evaluation.Summary = "程序侧和样板目录都相对上次同步发生了不同修改，请选择以哪一侧为准。";
            }
            return evaluation;
        }

        public static SyncApplyResult ApplyModelToDirectory(TemplateDefinition model, string directory, AppStateStore store)
        {
            SyncApplyResult result = new SyncApplyResult();
            List<string> errors = TemplateValidator.Validate(model);
            if (errors.Count > 0)
            {
                result.Error = "模板无效：" + string.Join("；", errors.ToArray());
                return result;
            }
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            {
                result.Error = "样板目录不存在或不可访问。";
                return result;
            }
            string root;
            try
            {
                root = Path.GetFullPath(directory);
            }
            catch (Exception ex)
            {
                result.Error = "样板目录路径无效：" + ex.Message;
                return result;
            }
            string readmePath = Path.Combine(root, TemplateConstants.ReadmeFileName);
            if (Directory.Exists(readmePath))
            {
                result.Error = "样板目录中的 说明.md 是一个文件夹，无法写入。";
                return result;
            }
            TemplateDirectoryInspection inspection = TemplateDirectoryInspector.Inspect(root);
            if (!inspection.DirectoryAvailable)
            {
                result.Error = inspection.Error ?? "无法扫描样板目录。";
                return result;
            }

            Dictionary<string, bool> desired = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (FolderSpec folder in model.ActiveFolders)
            {
                string normalized = TemplateNormalizer.NormalizeRelativePath(folder.Path);
                desired[normalized] = true;
                string full = Path.Combine(root, normalized.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(full))
                {
                    result.Error = "模板要求创建文件夹，但样板目录中已有同名文件：" + normalized;
                    return result;
                }
            }
            List<string> extraFolders = new List<string>();
            foreach (string actual in inspection.ActualFolders)
            {
                if (!desired.ContainsKey(actual))
                {
                    extraFolders.Add(actual);
                }
            }
            extraFolders.Sort(delegate(string left, string right)
            {
                int depth = Depth(right).CompareTo(Depth(left));
                if (depth != 0)
                {
                    return depth;
                }
                return StringComparer.OrdinalIgnoreCase.Compare(left, right);
            });
            List<string> blockers = new List<string>();
            foreach (string extra in extraFolders)
            {
                string full = Path.Combine(root, extra.Replace('/', Path.DirectorySeparatorChar));
                if (Directory.Exists(full) && Directory.GetFileSystemEntries(full).Length > 0)
                {
                    blockers.Add(extra);
                }
            }
            if (blockers.Count > 0)
            {
                result.Error = "以下待移除的文件夹不是空目录，程序不会删除其中的内容：\n" + string.Join("\n", blockers.ToArray());
                return result;
            }

            string originalReadme = null;
            bool readmeExisted = File.Exists(readmePath);
            string backupPath = "";
            try
            {
                if (readmeExisted)
                {
                    originalReadme = File.ReadAllText(readmePath, Encoding.UTF8);
                    backupPath = store.BackupReadme(readmePath);
                    result.BackupPath = backupPath;
                }
            }
            catch (Exception ex)
            {
                result.Error = "备份原说明.md 失败，未做任何修改：" + ex.Message;
                return result;
            }

            List<string> createdDirs = new List<string>();
            List<string> deletedDirs = new List<string>();
            bool readmeWritten = false;
            try
            {
                List<FolderSpec> sorted = new List<FolderSpec>(model.ActiveFolders);
                sorted.Sort(delegate(FolderSpec left, FolderSpec right)
                {
                    int depth = Depth(left.Path).CompareTo(Depth(right.Path));
                    if (depth != 0)
                    {
                        return depth;
                    }
                    return StringComparer.OrdinalIgnoreCase.Compare(left.Path, right.Path);
                });
                foreach (FolderSpec folder in sorted)
                {
                    string normalized = TemplateNormalizer.NormalizeRelativePath(folder.Path);
                    string full = Path.Combine(root, normalized.Replace('/', Path.DirectorySeparatorChar));
                    if (!Directory.Exists(full))
                    {
                        Directory.CreateDirectory(full);
                        createdDirs.Add(full);
                        result.Applied.Add("创建文件夹：" + normalized + "/");
                    }
                }
                foreach (string extra in extraFolders)
                {
                    string full = Path.Combine(root, extra.Replace('/', Path.DirectorySeparatorChar));
                    if (Directory.Exists(full))
                    {
                        Directory.Delete(full, false);
                        deletedDirs.Add(full);
                        result.Applied.Add("删除空文件夹：" + extra + "/");
                    }
                }
                string rendered = MarkdownTemplateCodec.Render(model);
                AppStateStore.WriteAtomically(readmePath, rendered);
                readmeWritten = true;
                result.Applied.Add("写入说明.md" + (backupPath.Length > 0 ? "（已备份原文件）" : "（原文件不存在）"));
                result.Success = true;
                return result;
            }
            catch (Exception ex)
            {
                string rollbackNote = "";
                try
                {
                    if (readmeWritten)
                    {
                        if (readmeExisted && originalReadme != null)
                        {
                            File.WriteAllText(readmePath, originalReadme, new UTF8Encoding(false));
                        }
                        else if (!readmeExisted && File.Exists(readmePath))
                        {
                            File.Delete(readmePath);
                        }
                    }
                    for (int i = createdDirs.Count - 1; i >= 0; i--)
                    {
                        if (Directory.Exists(createdDirs[i]) && Directory.GetFileSystemEntries(createdDirs[i]).Length == 0)
                        {
                            Directory.Delete(createdDirs[i], false);
                        }
                    }
                    for (int i = deletedDirs.Count - 1; i >= 0; i--)
                    {
                        Directory.CreateDirectory(deletedDirs[i]);
                    }
                }
                catch (Exception rollbackError)
                {
                    rollbackNote = "；回滚时出错：" + rollbackError.Message;
                }
                result.Error = "应用模板失败：" + ex.Message + rollbackNote;
                result.Success = false;
                result.Applied.Clear();
                return result;
            }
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
