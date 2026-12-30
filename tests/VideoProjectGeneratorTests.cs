using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using VideoProjectGenerator.Core;

namespace VideoProjectGenerator.Tests
{
    internal static class Program
    {
        private static int passed;
        private static int failed;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            string templateReadme = args.Length > 0 ? args[0] : "";
            try
            {
                TestDefaultTemplateAndRoundTrip();
                TestExistingTemplateIfRequested(templateReadme);
                TestProjectNameBuilder();
                TestProjectCreation();
                TestValidation();
                TestParserErrors();
                TestStatePersistence();
                TestSyncFlow();
                TestSyncBlockersAndInconsistency();
            }
            catch (Exception ex)
            {
                Console.WriteLine("未捕获异常：" + ex);
                failed++;
            }
            Console.WriteLine();
            Console.WriteLine("通过 " + passed + " 项，失败 " + failed + " 项。");
            return failed == 0 ? 0 : 1;
        }

        private static void Check(bool condition, string name)
        {
            if (condition)
            {
                passed++;
                Console.WriteLine("  [通过] " + name);
            }
            else
            {
                failed++;
                Console.WriteLine("  [失败] " + name);
            }
        }

        private static void Section(string name)
        {
            Console.WriteLine();
            Console.WriteLine("== " + name + " ==");
        }

        private static string NewTempDir()
        {
            string path = Path.Combine(Path.GetTempPath(), "vpg-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private static void DeleteTemp(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
            }
            catch
            {
            }
        }

        private static TemplateDefinition Default()
        {
            return DefaultTemplate.Load();
        }

        private static void TestDefaultTemplateAndRoundTrip()
        {
            Section("默认模板与往返");
            TemplateDefinition template = Default();
            Check(template.ActiveFolders.Count == 4, "默认模板包含四个当前文件夹");
            Check(template.FutureFolders.Count == 7, "默认模板保留七个未来扩展项");
            Check(TemplateValidator.Validate(template).Count == 0, "默认模板校验通过");
            string text = MarkdownTemplateCodec.Render(template);
            Check(text.Contains(TemplateConstants.BeginMarker) && text.Contains(TemplateConstants.EndMarker), "生成的说明包含受管区块标记");
            TemplateParseResult parsed = MarkdownTemplateCodec.Parse(text);
            Check(parsed.Success && !parsed.Template.ActiveFolders.Exists(delegate(FolderSpec f) { return f.Path == "Export"; }), "Export 不在当前启用的文件夹中");
            Check(parsed.Success, "默认模板生成的说明可被解析");
            Check(parsed.Success && TemplateComparer.AreEquivalent(parsed.Template, template), "默认模板生成—解析往返等价");

            template.ManualBefore = "手工前置说明\n第二行";
            template.ManualAfter = "手工后置说明";
            text = MarkdownTemplateCodec.Render(template);
            parsed = MarkdownTemplateCodec.Parse(text);
            Check(parsed.Success, "带手工正文的说明可被解析");
            Check(parsed.Success && parsed.Template.ManualBefore == template.ManualBefore, "手工前置正文被保留");
            Check(parsed.Success && parsed.Template.ManualAfter == template.ManualAfter, "手工后置正文被保留");

            TemplateDefinition nested = Default();
            FolderSpec child = new FolderSpec();
            child.Path = "Img/Thumbs";
            child.Description = "缩略图 | 测试 竖线转义";
            nested.ActiveFolders.Add(child);
            Check(TemplateValidator.Validate(nested).Count == 0, "支持多级文件夹");
            TemplateParseResult nestedParsed = MarkdownTemplateCodec.Parse(MarkdownTemplateCodec.Render(nested));
            Check(nestedParsed.Success, "多级文件夹往返可解析");
            Check(nestedParsed.Success && nestedParsed.Template.ActiveFolders.Exists(delegate(FolderSpec f) { return f.Path == "Img/Thumbs" && f.Description == child.Description; }), "多级文件夹与表格转义往返一致");
        }

        private static void TestExistingTemplateIfRequested(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }
            Section("现有样板文件对比");
            if (!File.Exists(path))
            {
                Console.WriteLine("  [跳过] 未找到指定样板说明：" + path);
                return;
            }
            string actual = File.ReadAllText(path, Encoding.UTF8);
            string expected = MarkdownTemplateCodec.Render(Default());
            Check(StripMarkers(actual) == StripMarkers(expected), "现有样板正文与程序生成正文一致（忽略标记行）");
            Check(actual.Contains(TemplateConstants.BeginMarker) && actual.Contains(TemplateConstants.EndMarker), "现有样板已包含受管区块标记");
            TemplateParseResult parsed = MarkdownTemplateCodec.Parse(actual);
            Check(parsed.Success, "现有样板说明可被程序解析");
        }

        private static string StripMarkers(string text)
        {
            string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
            List<string> kept = new List<string>();
            foreach (string line in normalized.Split('\n'))
            {
                if (line.Trim() == TemplateConstants.BeginMarker || line.Trim() == TemplateConstants.EndMarker)
                {
                    continue;
                }
                kept.Add(line);
            }
            return string.Join("\n", kept.ToArray()).Trim();
        }

        private static void TestProjectCreation()
        {
            Section("创建新工程");
            string parent = NewTempDir();
            try
            {
                TemplateDefinition template = Default();
                FolderSpec nested = new FolderSpec();
                nested.Path = "Img/Thumbs";
                nested.Description = "缩略图";
                template.ActiveFolders.Add(nested);
                TemplateValidator.Validate(template);
                ProjectCreationResult result = ProjectCreator.Create(template, parent, "  春节短片  ", "");
                Check(result.Success, "使用中文工程名并去除首尾空白创建成功");
                string root = Path.Combine(parent, "春节短片");
                Check(result.Success && Directory.Exists(Path.Combine(root, "Img")), "创建 Img");
                Check(result.Success && Directory.Exists(Path.Combine(root, "Music")), "创建 Music");
                Check(result.Success && Directory.Exists(Path.Combine(root, "Object")), "创建 Object");
                Check(result.Success && Directory.Exists(Path.Combine(root, "Video")), "创建 Video");
                Check(result.Success && Directory.Exists(Path.Combine(root, "Img", "Thumbs")), "创建多级文件夹");
                Check(result.Success && !Directory.Exists(Path.Combine(root, "Export")), "不创建未来扩展目录");
                string readme = Path.Combine(root, TemplateConstants.ReadmeFileName);
                Check(result.Success && File.Exists(readme), "生成说明.md");
                Check(result.Success && File.ReadAllText(readme, Encoding.UTF8) == MarkdownTemplateCodec.Render(template), "说明.md 内容来自模型");
                byte[] bytes = File.ReadAllBytes(readme);
                Check(!(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF), "说明.md 为 UTF-8 无 BOM");
                Check(result.Success && normalizedNames(root).Contains("说明.md"), "工程根目录包含说明文件");
                string autoName = ProjectNameBuilder.BuildDefault(new DateTime(2026, 12, 30), "春节短片");
                ProjectCreationResult autoResult = ProjectCreator.Create(template, parent, autoName, "");
                Check(autoResult.Success && Directory.Exists(Path.Combine(parent, autoName)), "自动生成的默认工程名称可直接创建工程");
                ProjectCreationResult second = ProjectCreator.Create(template, parent, "春节短片", "");
                Check(!second.Success && second.Error.Contains("已存在"), "同名目标已存在时拒绝覆盖");
            }
            finally
            {
                DeleteTemp(parent);
            }
        }

        private static void TestProjectNameBuilder()
        {
            Section("默认工程名称");
            DateTime date = new DateTime(2026, 12, 30);
            Check(ProjectNameBuilder.BuildDefault(date, "") == "Video_20261230", "项目名字为空时使用日期名称");
            Check(ProjectNameBuilder.BuildDefault(date, "   ") == "Video_20261230", "空白项目名字不留下结尾下划线");
            Check(ProjectNameBuilder.BuildDefault(date, "春节短片") == "Video_20261230_春节短片", "中文项目名字使用默认格式");
            Check(ProjectNameBuilder.BuildDefault(date, "A/B:C*") == "Video_20261230_A_B_C_", "非法文件名字符在默认名称中替换为下划线");
            Check(ProjectNameBuilder.BuildDefault(date, "  春季 短片  ") == "Video_20261230_春季 短片", "项目名字首尾空白被移除但内部空格保留");
            Check(ProjectNameBuilder.BuildDefault(date, "项目. ") == "Video_20261230_项目", "片段末尾点和空格被移除");
            Check(ProjectNameBuilder.BuildDefault(date, "...") == "Video_20261230", "只有末尾点号的片段不会生成非法名称");
            string longName = new string('长', 300);
            Check(ProjectNameBuilder.BuildDefault(date, longName).Length > 300, "默认名称不静默截断超长项目名字");
            string original = "A/B:C*";
            ProjectNameBuilder.BuildDefault(date, original);
            Check(original == "A/B:C*", "安全处理不修改原始项目名字");
            string error;
            string validDefault = ProjectNameBuilder.BuildDefault(date, "春节短片");
            Check(PathRules.IsValidProjectName(validDefault, out error), "生成的默认名称通过现有名称校验");
            Check(ProjectNameBuilder.BuildDatePrefix(date) == "Video_20261230", "日期前缀固定为四位年两位月两位日");
        }

        private static List<string> normalizedNames(string root)
        {
            List<string> names = new List<string>();
            foreach (string item in Directory.GetFileSystemEntries(root))
            {
                names.Add(Path.GetFileName(item));
            }
            return names;
        }

        private static void TestValidation()
        {
            Section("校验与拒绝");
            string parent = NewTempDir();
            string templateDir = Path.Combine(parent, "模板");
            Directory.CreateDirectory(templateDir);
            try
            {
                TemplateDefinition template = Default();
                string[] badNames = new string[] { "", "CON", "con.txt", "NUL.mp4", "a|b", "a/b", "a\\b", "..", ".", "bad.", "a\tb", new string('x', 300) };
                foreach (string name in badNames)
                {
                    ProjectCreationResult bad = ProjectCreator.Create(template, parent, name, "");
                    Check(!bad.Success, "拒绝非法工程名：" + (name.Length > 20 ? "(过长名称)" : name.Replace("\t", "<TAB>")));
                }
                string segmentError;
                Check(!PathRules.IsValidProjectName("bad ", out segmentError), "名称校验拒绝末尾空格");
                ProjectCreationResult missingParent = ProjectCreator.Create(template, Path.Combine(parent, "不存在"), "工程", "");
                Check(!missingParent.Success, "保存位置不存在时拒绝");
                ProjectCreationResult insideTemplate = ProjectCreator.Create(template, templateDir, "工程", templateDir);
                Check(!insideTemplate.Success && !Directory.Exists(Path.Combine(templateDir, "工程")), "不允许在样板目录内生成工程");
                TemplateDefinition invalid = Default();
                invalid.ActiveFolders[0].Description = "";
                ProjectCreationResult invalidTemplate = ProjectCreator.Create(invalid, parent, "无效模板工程", "");
                Check(!invalidTemplate.Success && !Directory.Exists(Path.Combine(parent, "无效模板工程")), "缺少描述的模板不能生成工程");
                TemplateDefinition invalidTree = Default();
                FolderSpec orphan = new FolderSpec();
                orphan.Path = "VideoExtras/Sub";
                orphan.Description = "子目录";
                invalidTree.ActiveFolders.Add(orphan);
                Check(TemplateValidator.Validate(invalidTree).Count > 0, "多级路径缺少上级目录时校验失败");
            }
            finally
            {
                DeleteTemp(parent);
            }
        }

        private static void TestParserErrors()
        {
            Section("说明文档错误处理");
            string valid = MarkdownTemplateCodec.Render(Default());
            TemplateParseResult noBegin = MarkdownTemplateCodec.Parse(valid.Replace(TemplateConstants.BeginMarker, ""));
            Check(!noBegin.Success, "缺少开始标记被拒绝");
            TemplateParseResult noEnd = MarkdownTemplateCodec.Parse(valid.Replace(TemplateConstants.EndMarker, ""));
            Check(!noEnd.Success, "缺少结束标记被拒绝");
            TemplateParseResult duplicate = MarkdownTemplateCodec.Parse(valid.Replace(TemplateConstants.BeginMarker, TemplateConstants.BeginMarker + "\n" + TemplateConstants.BeginMarker));
            Check(!duplicate.Success, "重复开始标记被拒绝");
            TemplateParseResult badHeading = MarkdownTemplateCodec.Parse(valid.Replace("## 使用和整理约定", "## 使用约定"));
            Check(!badHeading.Success, "标准章节标题错误被拒绝");
            TemplateParseResult badTree = MarkdownTemplateCodec.Parse(valid.Replace("├─ Img/", "├─ Images/"));
            Check(!badTree.Success, "结构树与作用表不一致被拒绝");
            TemplateParseResult badRow = MarkdownTemplateCodec.Parse(valid.Replace("| `Img/` |", "| `Img/` | 额外 |"));
            Check(!badRow.Success, "作用表列数错误被拒绝");
            TemplateParseResult empty = MarkdownTemplateCodec.Parse("");
            Check(!empty.Success, "空文档被拒绝");
        }

        private static void TestStatePersistence()
        {
            Section("程序状态");
            string data = NewTempDir();
            try
            {
                AppStateStore store = new AppStateStore(data);
                List<string> warnings;
                AppState state = store.Load(out warnings);
                Check(state.ActiveTemplate != null && warnings.Count == 0, "首次运行时初始化内置模板");
                Check(state.TemplateDirectory == "", "首次运行不写死本机样板目录");
                state.TemplateDirectory = "";
                store.Save(state);
                AppState loaded = store.Load(out warnings);
                Check(warnings.Count == 0 && loaded.ActiveTemplate.Name == state.ActiveTemplate.Name, "状态保存后可读回");
                Check(File.Exists(store.StatePath), "状态写入用户数据目录");

                File.WriteAllText(store.StatePath, "{ 这不是有效 JSON", Encoding.UTF8);
                List<string> corruptWarnings;
                AppState fallback = store.Load(out corruptWarnings);
                Check(corruptWarnings.Count > 0 && fallback.ActiveTemplate != null, "损坏的状态报告错误并提供内置模板");
                Check(File.ReadAllText(store.StatePath, Encoding.UTF8) == "{ 这不是有效 JSON", "损坏的状态文件不被静默覆盖");
            }
            finally
            {
                DeleteTemp(data);
            }
        }

        private static void WriteTemplateToDirectory(TemplateDefinition template, string dir)
        {
            foreach (FolderSpec folder in template.ActiveFolders)
            {
                Directory.CreateDirectory(Path.Combine(dir, folder.Path.Replace('/', Path.DirectorySeparatorChar)));
            }
            AppStateStore.WriteAtomically(Path.Combine(dir, TemplateConstants.ReadmeFileName), MarkdownTemplateCodec.Render(template));
        }

        private static AppState NewLinkedState(AppStateStore store, TemplateDefinition model, string dir)
        {
            List<string> warnings;
            AppState state = store.Load(out warnings);
            state.ActiveTemplate = model.Clone();
            state.Baseline = model.Clone();
            state.TemplateDirectory = dir;
            store.Save(state);
            return state;
        }

        private static void TestSyncFlow()
        {
            Section("双向同步流程");
            string parent = NewTempDir();
            string dir = Path.Combine(parent, "样板");
            string data = Path.Combine(parent, "程序数据");
            Directory.CreateDirectory(dir);
            try
            {
                TemplateDefinition model = Default();
                WriteTemplateToDirectory(model, dir);
                AppStateStore store = new AppStateStore(data);
                AppState state = NewLinkedState(store, model, dir);
                SyncEvaluation eval = TemplateSyncService.Evaluate(state);
                Check(eval.Kind == SyncKind.Consistent, "初始两侧一致");

                TemplateDefinition appChanged = model.Clone();
                appChanged.ActiveFolders[0].Description = "程序侧修改后的图片用途";
                state.ActiveTemplate = appChanged;
                eval = TemplateSyncService.Evaluate(state);
                Check(eval.Kind == SyncKind.AppChanged, "识别仅程序侧修改");
                List<string> diff = TemplateDiffBuilder.DescribeChanges(state.Baseline, appChanged);
                Check(diff.Count > 0 && diff.Exists(delegate(string line) { return line.Contains("图片用途"); }), "差异预览列出程序侧变化");
                SyncApplyResult applied = TemplateSyncService.ApplyModelToDirectory(appChanged, dir, store);
                Check(applied.Success, "确认后将程序模板应用到样板目录");
                Check(File.ReadAllText(Path.Combine(dir, TemplateConstants.ReadmeFileName), Encoding.UTF8) == MarkdownTemplateCodec.Render(appChanged), "样板说明已更新");
                state.Baseline = appChanged.Clone();
                store.Save(state);
                Check(TemplateSyncService.Evaluate(state).Kind == SyncKind.Consistent, "成功应用后两侧一致");

                TemplateDefinition external = appChanged.Clone();
                external.FutureFolders[0].Description = "样板目录外部修改的成片说明";
                WriteTemplateToDirectory(external, dir);
                eval = TemplateSyncService.Evaluate(state);
                Check(eval.Kind == SyncKind.DirectoryChanged, "识别仅样板目录修改");
                state.ActiveTemplate = eval.Inspection.ParseResult.Template.Clone();
                state.Baseline = eval.Inspection.ParseResult.Template.Clone();
                store.Save(state);
                Check(TemplateSyncService.Evaluate(state).Kind == SyncKind.Consistent, "导入样板目录修改后两侧一致");
                Check(state.ActiveTemplate.FutureFolders[0].Description == "样板目录外部修改的成片说明", "样板目录修改导入程序模板");

                TemplateDefinition appConflict = state.ActiveTemplate.Clone();
                appConflict.ActiveFolders[1].Description = "程序侧冲突修改";
                state.ActiveTemplate = appConflict;
                TemplateDefinition dirConflict = state.Baseline.Clone();
                dirConflict.ActiveFolders[2].Description = "样板侧冲突修改";
                WriteTemplateToDirectory(dirConflict, dir);
                eval = TemplateSyncService.Evaluate(state);
                Check(eval.Kind == SyncKind.Conflict, "双方不同修改被识别为冲突");
                List<string> appDiff = TemplateDiffBuilder.DescribeChanges(state.Baseline, state.ActiveTemplate);
                List<string> dirDiff = TemplateDiffBuilder.DescribeChanges(state.Baseline, eval.Inspection.ParseResult.Template);
                Check(appDiff.Count > 0 && dirDiff.Count > 0, "冲突时提供双方差异");
                SyncApplyResult resolve = TemplateSyncService.ApplyModelToDirectory(appConflict, dir, store);
                Check(resolve.Success, "冲突时选择以程序为准并应用成功");
                state.Baseline = appConflict.Clone();
                store.Save(state);
                Check(TemplateSyncService.Evaluate(state).Kind == SyncKind.Consistent, "冲突以程序为准后同步成功");

                TemplateDefinition same = state.Baseline.Clone();
                state.ActiveTemplate = same.Clone();
                WriteTemplateToDirectory(same, dir);
                Check(TemplateSyncService.Evaluate(state).Kind == SyncKind.Consistent, "两侧相同修改保持可同步");
            }
            finally
            {
                DeleteTemp(parent);
            }
        }

        private static void TestSyncBlockersAndInconsistency()
        {
            Section("同步保护与不一致");
            string parent = NewTempDir();
            string dir = Path.Combine(parent, "样板");
            string data = Path.Combine(parent, "程序数据");
            Directory.CreateDirectory(dir);
            try
            {
                TemplateDefinition model = Default();
                FolderSpec extra = new FolderSpec();
                extra.Path = "Extra";
                extra.Description = "额外目录";
                model.ActiveFolders.Add(extra);
                WriteTemplateToDirectory(model, dir);
                AppStateStore store = new AppStateStore(data);
                AppState state = NewLinkedState(store, model, dir);
                TemplateDefinition withoutExtra = model.Clone();
                withoutExtra.ActiveFolders.RemoveAll(delegate(FolderSpec f) { return f.Path == "Extra"; });
                state.ActiveTemplate = withoutExtra;
                string extraDir = Path.Combine(dir, "Extra");
                File.WriteAllText(Path.Combine(extraDir, "important.txt"), "不要删除", Encoding.UTF8);
                SyncEvaluation eval = TemplateSyncService.Evaluate(state);
                Check(eval.Kind == SyncKind.AppChanged, "删除非空目录前仍识别为程序侧变化");
                string readmeBefore = File.ReadAllText(Path.Combine(dir, TemplateConstants.ReadmeFileName), Encoding.UTF8);
                SyncApplyResult blocked = TemplateSyncService.ApplyModelToDirectory(withoutExtra, dir, store);
                Check(!blocked.Success && blocked.Error.Contains("Extra"), "待删除目录非空时阻止应用");
                Check(File.Exists(Path.Combine(extraDir, "important.txt")), "非空目录中的文件未被删除");
                Check(File.ReadAllText(Path.Combine(dir, TemplateConstants.ReadmeFileName), Encoding.UTF8) == readmeBefore, "被阻止时说明.md 不变");

                File.WriteAllText(Path.Combine(dir, "stray.txt"), "保留", Encoding.UTF8);
                TemplateDirectoryInspection withStray = TemplateDirectoryInspector.Inspect(dir);
                Check(withStray.IsConsistent && withStray.ExtraFiles.Contains("stray.txt"), "无关文件被识别为额外文件");
                File.Delete(Path.Combine(extraDir, "important.txt"));
                SyncApplyResult removed = TemplateSyncService.ApplyModelToDirectory(withoutExtra, dir, store);
                Check(removed.Success && !Directory.Exists(extraDir), "空目录可被模板移除");
                Check(File.Exists(Path.Combine(dir, "stray.txt")), "无关文件不会被程序删除");
                TemplateDefinition generated = withoutExtra.Clone();
                ProjectCreationResult created = ProjectCreator.Create(generated, parent, "生成测试", dir);
                Check(created.Success && !File.Exists(Path.Combine(created.TargetRoot, "stray.txt")), "无关文件不会被复制到新工程");

                state.ActiveTemplate = withoutExtra.Clone();
                state.Baseline = withoutExtra.Clone();
                store.Save(state);
                Directory.CreateDirectory(Path.Combine(dir, "NewFolder"));
                TemplateDirectoryInspection inconsistent = TemplateDirectoryInspector.Inspect(dir);
                Check(!inconsistent.IsConsistent && inconsistent.MissingInReadme.Contains("NewFolder"), "检测到目录中有但说明表没有的新文件夹");
                Check(TemplateSyncService.Evaluate(state).Kind == SyncKind.Inconsistent, "不一致状态被报告");
                TemplateDefinition draft = TemplateDirectoryInspector.BuildDirectoryAuthoritativeModel(inconsistent);
                Check(draft != null && draft.ActiveFolders.Exists(delegate(FolderSpec f) { return f.Path == "NewFolder" && f.Description == ""; }), "以目录为准导入时新文件夹为待补全草稿");
                Check(TemplateValidator.Validate(draft).Exists(delegate(string line) { return line.Contains("NewFolder"); }), "待补全用途的草稿校验失败");
                draft.ActiveFolders.Find(delegate(FolderSpec f) { return f.Path == "NewFolder"; }).Description = "新补充的用途";
                Check(TemplateValidator.Validate(draft).Count == 0, "补全描述后草稿有效");
                SyncApplyResult fixedByModel = TemplateSyncService.ApplyModelToDirectory(draft, dir, store);
                Check(fixedByModel.Success, "可将补全后的模型应用回样板目录");
                Check(TemplateDirectoryInspector.Inspect(dir).IsConsistent, "应用后目录与说明重新一致");

                Directory.Delete(Path.Combine(dir, "Music"), false);
                TemplateDirectoryInspection missing = TemplateDirectoryInspector.Inspect(dir);
                Check(!missing.IsConsistent && missing.MissingOnDisk.Contains("Music"), "检测到说明表列出但目录缺失的文件夹");
                SyncApplyResult restored = TemplateSyncService.ApplyModelToDirectory(draft, dir, store);
                Check(restored.Success && Directory.Exists(Path.Combine(dir, "Music")), "以说明表为准应用会补建缺失目录");
                Check(TemplateDirectoryInspector.Inspect(dir).IsConsistent, "补建后目录与说明一致");
            }
            finally
            {
                DeleteTemp(parent);
            }
        }
    }
}
