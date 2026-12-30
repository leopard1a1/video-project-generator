using System;
using System.Collections.Generic;
using System.Text;

namespace VideoProjectGenerator.Core
{
    public sealed class TemplateParseResult
    {
        public TemplateDefinition Template { get; set; }
        public List<string> Errors { get; set; }
        public bool Success { get { return Errors.Count == 0 && Template != null; } }

        public TemplateParseResult()
        {
            Errors = new List<string>();
        }
    }

    public static class MarkdownTemplateCodec
    {
        public const string SectionStructure = "当前结构";
        public const string SectionRoles = "当前文件夹和文件的作用";
        public const string SectionUsage = "使用和整理约定";
        public const string SectionFuture = "以后可能用到的扩展（当前不创建）";
        public const string SectionMaintenance = "维护约定";

        private const string FutureIntro = "下面只是以后按需扩展的方向。**它们当前不存在，也不是生成新工程时必须创建的目录**；只有项目确实需要时再添加，并同步更新本说明。";

        private static readonly string[] SectionOrder = new string[]
        {
            SectionStructure, SectionRoles, SectionUsage, SectionFuture, SectionMaintenance
        };

        public static string Render(TemplateDefinition template)
        {
            TemplateDefinition model = template.Clone();
            TemplateNormalizer.Normalize(model);
            StringBuilder builder = new StringBuilder();
            string before = (model.ManualBefore ?? "").Trim('\r', '\n');
            if (before.Length > 0)
            {
                builder.Append(before);
                builder.Append("\n\n");
            }
            builder.Append(TemplateConstants.BeginMarker);
            builder.Append('\n');
            builder.Append(RenderManagedBody(model));
            builder.Append('\n');
            builder.Append(TemplateConstants.EndMarker);
            string after = (model.ManualAfter ?? "").Trim('\r', '\n');
            if (after.Length > 0)
            {
                builder.Append("\n\n");
                builder.Append(after);
            }
            builder.Append('\n');
            return builder.ToString();
        }

        public static string RenderManagedBody(TemplateDefinition template)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("# ").Append(template.Title).Append("\n");
            if (template.Intro != null && template.Intro.Count > 0)
            {
                sb.Append("\n");
                for (int i = 0; i < template.Intro.Count; i++)
                {
                    if (i > 0)
                    {
                        sb.Append("\n\n");
                    }
                    sb.Append(template.Intro[i].Replace("\r\n", "\n").Replace('\r', '\n'));
                }
                sb.Append("\n");
            }
            sb.Append("\n## ").Append(SectionStructure).Append("\n\n");
            sb.Append("```text\n");
            sb.Append(RenderTree(template));
            sb.Append("\n```\n");
            sb.Append("\n## ").Append(SectionRoles).Append("\n\n");
            sb.Append("| 名称 | 作用与放置内容 |\n");
            sb.Append("| --- | --- |\n");
            for (int i = 0; i < template.ActiveFolders.Count; i++)
            {
                FolderSpec folder = template.ActiveFolders[i];
                sb.Append("| `").Append(folder.Path).Append("/` | ").Append(EscapeCell(folder.Description)).Append(" |\n");
            }
            sb.Append("| `").Append(TemplateConstants.ReadmeFileName).Append("` | ").Append(EscapeCell(template.ReadmeDescription)).Append(" |\n");
            if (template.AdditionalNotes != null && template.AdditionalNotes.Count > 0)
            {
                sb.Append("\n补充约定：\n\n");
                for (int i = 0; i < template.AdditionalNotes.Count; i++)
                {
                    sb.Append("- ").Append(template.AdditionalNotes[i]).Append("\n");
                }
            }
            sb.Append("\n## ").Append(SectionUsage).Append("\n\n");
            AppendBullets(sb, template.Conventions);
            sb.Append("\n## ").Append(SectionFuture).Append("\n\n");
            sb.Append(FutureIntro).Append("\n\n");
            sb.Append("| 可选目录 | 以后适合放什么 | 何时添加 |\n");
            sb.Append("| --- | --- | --- |\n");
            for (int i = 0; i < template.FutureFolders.Count; i++)
            {
                FutureFolderSpec future = template.FutureFolders[i];
                sb.Append("| `").Append(future.Name).Append("/` | ").Append(EscapeCell(future.Description)).Append(" | ").Append(EscapeCell(future.When)).Append(" |\n");
            }
            sb.Append("\n## ").Append(SectionMaintenance).Append("\n\n");
            AppendBullets(sb, template.Maintenance);
            return sb.ToString().TrimEnd('\n');
        }

        private static void AppendBullets(StringBuilder sb, List<string> items)
        {
            if (items == null)
            {
                return;
            }
            for (int i = 0; i < items.Count; i++)
            {
                sb.Append("- ").Append(items[i]).Append("\n");
            }
        }

        public static string RenderTree(TemplateDefinition template)
        {
            return RenderTree(template.Name, template.ActiveFolders);
        }

        public static string RenderTree(string templateName, List<FolderSpec> folders)
        {
            TreeNode root = new TreeNode();
            root.Name = templateName;
            root.IsFolder = true;
            if (folders != null)
            {
                foreach (FolderSpec folder in folders)
                {
                    if (folder == null || string.IsNullOrEmpty(folder.Path))
                    {
                        continue;
                    }
                    string[] segments = TemplateNormalizer.NormalizeRelativePath(folder.Path).Split('/');
                    TreeNode parent = root;
                    for (int i = 0; i < segments.Length; i++)
                    {
                        TreeNode child = parent.FindChild(segments[i]);
                        if (child == null)
                        {
                            child = new TreeNode();
                            child.Name = segments[i];
                            child.IsFolder = true;
                            parent.Children.Add(child);
                        }
                        parent = child;
                    }
                }
            }
            TreeNode readme = new TreeNode();
            readme.Name = TemplateConstants.ReadmeFileName;
            readme.IsFolder = false;
            root.Children.Add(readme);
            StringBuilder sb = new StringBuilder();
            sb.Append(templateName).Append(TemplateConstants.RootSuffix);
            AppendTreeChildren(root.Children, "", sb);
            return sb.ToString();
        }

        private static void AppendTreeChildren(List<TreeNode> children, string prefix, StringBuilder sb)
        {
            for (int i = 0; i < children.Count; i++)
            {
                TreeNode node = children[i];
                bool last = i == children.Count - 1;
                sb.Append('\n').Append(prefix).Append(last ? "└─ " : "├─ ").Append(node.Name);
                if (node.IsFolder)
                {
                    sb.Append('/');
                }
                AppendTreeChildren(node.Children, prefix + (last ? "   " : "│  "), sb);
            }
        }

        private static string EscapeCell(string value)
        {
            if (value == null)
            {
                return "";
            }
            string text = value.Replace("\r\n", "\n").Replace('\r', '\n');
            text = text.Replace("\\", "\\\\").Replace("|", "\\|");
            text = text.Replace("\n", "<br>");
            return text;
        }

        private static string UnescapeCell(string value)
        {
            if (value == null)
            {
                return "";
            }
            string text = value;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\\' && i + 1 < text.Length && (text[i + 1] == '\\' || text[i + 1] == '|'))
                {
                    sb.Append(text[i + 1]);
                    i++;
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        public static TemplateParseResult Parse(string text)
        {
            TemplateParseResult result = new TemplateParseResult();
            if (text == null)
            {
                result.Errors.Add("说明文档为空。");
                return result;
            }
            string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
            int begin = normalized.IndexOf(TemplateConstants.BeginMarker, StringComparison.Ordinal);
            int end = normalized.IndexOf(TemplateConstants.EndMarker, StringComparison.Ordinal);
            if (begin < 0)
            {
                result.Errors.Add("找不到受管区块开始标记：" + TemplateConstants.BeginMarker);
                return result;
            }
            if (end < 0)
            {
                result.Errors.Add("找不到受管区块结束标记：" + TemplateConstants.EndMarker);
                return result;
            }
            if (normalized.IndexOf(TemplateConstants.BeginMarker, begin + TemplateConstants.BeginMarker.Length, StringComparison.Ordinal) >= 0)
            {
                result.Errors.Add("存在多个受管区块开始标记。");
            }
            if (normalized.IndexOf(TemplateConstants.EndMarker, end + TemplateConstants.EndMarker.Length, StringComparison.Ordinal) >= 0)
            {
                result.Errors.Add("存在多个受管区块结束标记。");
            }
            if (end < begin)
            {
                result.Errors.Add("受管区块结束标记出现在开始标记之前。");
            }
            if (result.Errors.Count > 0)
            {
                return result;
            }

            TemplateDefinition model = TemplateDefinition.CreateEmpty();
            model.ManualBefore = normalized.Substring(0, begin).Trim('\r', '\n');
            model.ManualAfter = normalized.Substring(end + TemplateConstants.EndMarker.Length).Trim('\r', '\n');
            string managed = normalized.Substring(begin + TemplateConstants.BeginMarker.Length, end - begin - TemplateConstants.BeginMarker.Length).Trim('\n');
            List<string> lines = new List<string>(managed.Split('\n'));
            int index = 0;
            SkipBlank(lines, ref index);
            if (index >= lines.Count || !lines[index].StartsWith("# ", StringComparison.Ordinal))
            {
                result.Errors.Add("受管区块必须以 '# 标题' 开始。");
                return result;
            }
            model.Title = lines[index].Substring(2).Trim();
            index++;

            List<string> introLines = new List<string>();
            while (index < lines.Count && !lines[index].StartsWith("## ", StringComparison.Ordinal))
            {
                introLines.Add(lines[index]);
                index++;
            }
            model.Intro = ParseParagraphs(introLines);

            List<Section> sections = new List<Section>();
            string currentHeading = null;
            List<string> currentLines = new List<string>();
            while (index < lines.Count)
            {
                string line = lines[index];
                if (line.StartsWith("## ", StringComparison.Ordinal))
                {
                    if (currentHeading != null)
                    {
                        sections.Add(new Section(currentHeading, currentLines));
                    }
                    currentHeading = line.Substring(3).Trim();
                    currentLines = new List<string>();
                }
                else if (currentHeading != null)
                {
                    currentLines.Add(line);
                }
                else if (line.Trim().Length > 0)
                {
                    result.Errors.Add("简介区域出现无法识别的内容：" + line.Trim());
                }
                index++;
            }
            if (currentHeading != null)
            {
                sections.Add(new Section(currentHeading, currentLines));
            }
            if (sections.Count != SectionOrder.Length)
            {
                result.Errors.Add("受管区块的章节数量不正确，应包含：" + string.Join("、", SectionOrder) + "。");
                return result;
            }
            for (int i = 0; i < sections.Count; i++)
            {
                if (!string.Equals(sections[i].Heading, SectionOrder[i], StringComparison.Ordinal))
                {
                    result.Errors.Add("章节顺序或标题不正确：期望“" + SectionOrder[i] + "”，实际为“" + sections[i].Heading + "”。");
                }
            }
            if (result.Errors.Count > 0)
            {
                return result;
            }

            string treeRootLine;
            string treeBlock;
            ParseStructure(sections[0].Lines, result.Errors, out treeRootLine, out treeBlock);
            ParseRoles(sections[1].Lines, model, result.Errors);
            model.Conventions = ParseBulletSection(sections[2].Lines, SectionUsage, result.Errors);
            ParseFuture(sections[3].Lines, model, result.Errors);
            model.Maintenance = ParseBulletSection(sections[4].Lines, SectionMaintenance, result.Errors);

            if (!string.IsNullOrEmpty(treeRootLine))
            {
                if (!treeRootLine.EndsWith(TemplateConstants.RootSuffix, StringComparison.Ordinal))
                {
                    result.Errors.Add("结构树根名称必须以“" + TemplateConstants.RootSuffix + "”结尾。");
                }
                else
                {
                    model.Name = treeRootLine.Substring(0, treeRootLine.Length - TemplateConstants.RootSuffix.Length);
                }
            }
            TemplateNormalizer.Normalize(model);
            if (result.Errors.Count == 0)
            {
                List<string> validation = TemplateValidator.Validate(model);
                result.Errors.AddRange(validation);
            }
            if (result.Errors.Count == 0)
            {
                string expectedTree = RenderTree(model.Name, model.ActiveFolders);
                if (!string.Equals(expectedTree.Trim(), (treeBlock ?? "").Trim(), StringComparison.Ordinal))
                {
                    result.Errors.Add("“当前结构”代码块与“当前文件夹和文件的作用”表不一致。");
                }
            }
            if (result.Errors.Count == 0)
            {
                result.Template = model;
            }
            return result;
        }

        private static void SkipBlank(List<string> lines, ref int index)
        {
            while (index < lines.Count && lines[index].Trim().Length == 0)
            {
                index++;
            }
        }

        private static List<string> ParseParagraphs(List<string> lines)
        {
            List<string> paragraphs = new List<string>();
            StringBuilder current = new StringBuilder();
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    if (current.Length > 0)
                    {
                        paragraphs.Add(current.ToString().Trim());
                        current.Length = 0;
                    }
                }
                else
                {
                    if (current.Length > 0)
                    {
                        current.Append('\n');
                    }
                    current.Append(lines[i].TrimEnd());
                }
            }
            if (current.Length > 0)
            {
                paragraphs.Add(current.ToString().Trim());
            }
            return paragraphs;
        }

        private static void ParseStructure(List<string> body, List<string> errors, out string rootLine, out string block)
        {
            rootLine = "";
            block = "";
            int i = 0;
            SkipBlank(body, ref i);
            if (i >= body.Count || body[i].Trim() != "```text")
            {
                errors.Add("“当前结构”必须以 ```text 代码块给出目录树。");
                return;
            }
            i++;
            List<string> treeLines = new List<string>();
            while (i < body.Count && body[i].Trim() != "```")
            {
                treeLines.Add(body[i]);
                i++;
            }
            if (i >= body.Count)
            {
                errors.Add("“当前结构”代码块缺少结束的 ```。");
                return;
            }
            i++;
            SkipBlank(body, ref i);
            if (i < body.Count)
            {
                errors.Add("“当前结构”代码块后存在无法识别的内容：" + body[i].Trim());
            }
            block = string.Join("\n", treeLines.ToArray());
            if (treeLines.Count > 0)
            {
                rootLine = treeLines[0].Trim();
            }
            else
            {
                errors.Add("“当前结构”代码块为空。");
            }
        }

        private static void ParseRoles(List<string> body, TemplateDefinition model, List<string> errors)
        {
            int i = 0;
            SkipBlank(body, ref i);
            if (i >= body.Count)
            {
                errors.Add("缺少“当前文件夹和文件的作用”表。");
                return;
            }
            List<string> header;
            if (!TrySplitTableRow(body[i], out header) || header.Count != 2 || header[0] != "名称" || header[1] != "作用与放置内容")
            {
                errors.Add("“当前文件夹和文件的作用”表头不正确，应为：| 名称 | 作用与放置内容 |");
                return;
            }
            i++;
            if (i >= body.Count || !IsSeparatorRow(body[i], 2))
            {
                errors.Add("“当前文件夹和文件的作用”表缺少分隔行。");
                return;
            }
            i++;
            bool readmeSeen = false;
            while (i < body.Count && body[i].TrimStart().StartsWith("|", StringComparison.Ordinal))
            {
                List<string> cells;
                if (!TrySplitTableRow(body[i], out cells) || cells.Count != 2)
                {
                    errors.Add("“当前文件夹和文件的作用”表行格式不正确：" + body[i]);
                    i++;
                    continue;
                }
                string name = StripCode(cells[0]).Trim();
                string description = UnescapeCell(cells[1]).Trim();
                if (string.Equals(name, TemplateConstants.ReadmeFileName, StringComparison.OrdinalIgnoreCase))
                {
                    if (readmeSeen)
                    {
                        errors.Add("“当前文件夹和文件的作用”表中重复出现说明文件行。");
                    }
                    readmeSeen = true;
                    model.ReadmeDescription = description;
                }
                else
                {
                    string path = name.TrimEnd('/', '\\').Replace('\\', '/');
                    if (path.Length == 0)
                    {
                        errors.Add("“当前文件夹和文件的作用”表存在空路径行。");
                    }
                    else
                    {
                        FolderSpec folder = new FolderSpec();
                        folder.Path = path;
                        folder.Description = description;
                        model.ActiveFolders.Add(folder);
                    }
                }
                i++;
            }
            if (!readmeSeen)
            {
                errors.Add("“当前文件夹和文件的作用”表缺少“说明.md”行。");
            }
            SkipBlank(body, ref i);
            if (i < body.Count)
            {
                if (body[i].Trim() != "补充约定：")
                {
                    errors.Add("作用表后存在无法识别的内容：" + body[i].Trim());
                    return;
                }
                i++;
                while (i < body.Count)
                {
                    if (body[i].Trim().Length == 0)
                    {
                        i++;
                        continue;
                    }
                    string bullet = ParseBullet(body[i]);
                    if (bullet == null)
                    {
                        errors.Add("“补充约定”中存在非列表内容：" + body[i].Trim());
                    }
                    else if (bullet.Length > 0)
                    {
                        model.AdditionalNotes.Add(bullet);
                    }
                    i++;
                }
            }
        }

        private static List<string> ParseBulletSection(List<string> body, string label, List<string> errors)
        {
            List<string> items = new List<string>();
            for (int i = 0; i < body.Count; i++)
            {
                if (body[i].Trim().Length == 0)
                {
                    continue;
                }
                string bullet = ParseBullet(body[i]);
                if (bullet == null)
                {
                    errors.Add("“" + label + "”中存在非列表内容：" + body[i].Trim());
                }
                else if (bullet.Length > 0)
                {
                    items.Add(bullet);
                }
            }
            return items;
        }

        private static void ParseFuture(List<string> body, TemplateDefinition model, List<string> errors)
        {
            int i = 0;
            List<string> introLines = new List<string>();
            while (i < body.Count && !body[i].TrimStart().StartsWith("|", StringComparison.Ordinal))
            {
                introLines.Add(body[i]);
                i++;
            }
            List<string> introParagraphs = ParseParagraphs(introLines);
            if (introParagraphs.Count != 1 || introParagraphs[0] != FutureIntro)
            {
                errors.Add("“以后可能用到的扩展”说明段落与程序约定不一致。");
            }
            if (i >= body.Count)
            {
                errors.Add("“以后可能用到的扩展”缺少表格。");
                return;
            }
            List<string> header;
            if (!TrySplitTableRow(body[i], out header) || header.Count != 3 || header[0] != "可选目录" || header[1] != "以后适合放什么" || header[2] != "何时添加")
            {
                errors.Add("“以后可能用到的扩展”表头不正确。");
                return;
            }
            i++;
            if (i >= body.Count || !IsSeparatorRow(body[i], 3))
            {
                errors.Add("“以后可能用到的扩展”表缺少分隔行。");
                return;
            }
            i++;
            while (i < body.Count)
            {
                if (body[i].Trim().Length == 0)
                {
                    i++;
                    continue;
                }
                List<string> cells;
                if (!TrySplitTableRow(body[i], out cells) || cells.Count != 3)
                {
                    errors.Add("“以后可能用到的扩展”表行格式不正确：" + body[i].Trim());
                    i++;
                    continue;
                }
                FutureFolderSpec future = new FutureFolderSpec();
                future.Name = StripCode(cells[0]).Trim().TrimEnd('/', '\\').Replace('\\', '/');
                future.Description = UnescapeCell(cells[1]).Trim();
                future.When = UnescapeCell(cells[2]).Trim();
                model.FutureFolders.Add(future);
                i++;
            }
        }

        private static string StripCode(string value)
        {
            string text = (value ?? "").Trim();
            if (text.Length >= 2 && text[0] == '`' && text[text.Length - 1] == '`')
            {
                return text.Substring(1, text.Length - 2);
            }
            return text;
        }

        private static string ParseBullet(string line)
        {
            string trimmed = line.Trim();
            if (trimmed == "-")
            {
                return "";
            }
            if (trimmed.StartsWith("- ", StringComparison.Ordinal))
            {
                return trimmed.Substring(2).Trim();
            }
            return null;
        }

        private static bool IsSeparatorRow(string line, int count)
        {
            List<string> cells;
            if (!TrySplitTableRow(line, out cells) || cells.Count != count)
            {
                return false;
            }
            for (int i = 0; i < cells.Count; i++)
            {
                string cell = cells[i].Trim();
                if (cell.Length < 3)
                {
                    return false;
                }
                for (int j = 0; j < cell.Length; j++)
                {
                    if (cell[j] != '-' && cell[j] != ':' && cell[j] != ' ')
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private static bool TrySplitTableRow(string line, out List<string> cells)
        {
            cells = new List<string>();
            string trimmed = (line ?? "").Trim();
            if (trimmed.Length == 0 || trimmed[0] != '|')
            {
                return false;
            }
            if (trimmed[trimmed.Length - 1] != '|')
            {
                return false;
            }
            StringBuilder cell = new StringBuilder();
            for (int i = 1; i < trimmed.Length - 1; i++)
            {
                char c = trimmed[i];
                if (c == '\\' && i + 1 < trimmed.Length - 1)
                {
                    cell.Append(c);
                    cell.Append(trimmed[i + 1]);
                    i++;
                }
                else if (c == '|')
                {
                    cells.Add(cell.ToString().Trim());
                    cell.Length = 0;
                }
                else
                {
                    cell.Append(c);
                }
            }
            cells.Add(cell.ToString().Trim());
            return true;
        }

        private sealed class Section
        {
            public string Heading;
            public List<string> Lines;

            public Section(string heading, List<string> lines)
            {
                Heading = heading;
                Lines = lines;
            }
        }

        private sealed class TreeNode
        {
            public string Name;
            public bool IsFolder;
            public List<TreeNode> Children = new List<TreeNode>();

            public TreeNode FindChild(string name)
            {
                for (int i = 0; i < Children.Count; i++)
                {
                    if (string.Equals(Children[i].Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        return Children[i];
                    }
                }
                return null;
            }
        }
    }
}
