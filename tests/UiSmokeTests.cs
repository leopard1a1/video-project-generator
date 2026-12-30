using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using VideoProjectGenerator;
using VideoProjectGenerator.Core;

namespace VideoProjectGenerator.UiTests
{
    internal static class Program
    {
        private static int failures;

        [STAThread]
        private static int Main(string[] args)
        {
            string screenshotDir = args.Length > 0 ? args[0] : "";
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string parent = Path.Combine(Path.GetTempPath(), "vpg-ui-" + Guid.NewGuid().ToString("N"));
            string templateDir = Path.Combine(parent, "样板");
            string dataDir = Path.Combine(parent, "data");
            Directory.CreateDirectory(templateDir);
            try
            {
                TemplateDefinition template = DefaultTemplate.Load();
                foreach (FolderSpec folder in template.ActiveFolders)
                {
                    Directory.CreateDirectory(Path.Combine(templateDir, folder.Path.Replace('/', Path.DirectorySeparatorChar)));
                }
                AppStateStore.WriteAtomically(Path.Combine(templateDir, TemplateConstants.ReadmeFileName), MarkdownTemplateCodec.Render(template));
                AppStateStore store = new AppStateStore(dataDir);
                List<string> warnings;
                AppState state = store.Load(out warnings);
                state.ActiveTemplate = template.Clone();
                state.Baseline = template.Clone();
                state.TemplateDirectory = templateDir;
                store.Save(state);

                using (MainForm form = new MainForm(store))
                {
                    form.Show();
                    Application.DoEvents();
                    form.Refresh();
                    Application.DoEvents();
                    Check(form.Text == "视频工程创建器", "主窗口可创建并显示");
                    Label info = (Label)Reflect(form, "templateInfoLabel");
                    Check(info.Text.Contains("当前模板"), "主窗口显示当前模板信息");
                    SyncEvaluation eval = (SyncEvaluation)Reflect(form, "evaluation");
                    Check(eval != null && eval.Kind == SyncKind.Consistent, "主窗口启动时检测两侧一致");
                    TreeView tree = (TreeView)Reflect(form, "previewTree");
                    Check(tree.Nodes.Count == 1 && tree.Nodes[0].Nodes.Count == 5, "主窗口结构预览包含四个文件夹和说明文件");
                    Check(form.Icon != null, "主窗口已应用程序图标");
                    TextBox topicBox = (TextBox)Reflect(form, "projectTopicBox");
                    TextBox engineeringBox = (TextBox)Reflect(form, "engineeringNameBox");
                    CheckBox autoBox = (CheckBox)Reflect(form, "autoNameCheckBox");
                    Button restoreButton = (Button)Reflect(form, "restoreDefaultNameButton");
                    DateTime today = DateTime.Today;
                    Check(topicBox.Text == "", "启动时项目名字为空");
                    Check(autoBox.Checked, "启动时默认开启自动生成工程名称");
                    Check(engineeringBox.Text == ProjectNameBuilder.BuildDatePrefix(today), "项目名字为空时工程名称为 Video_日期");
                    topicBox.Text = "春节短片";
                    Application.DoEvents();
                    Check(engineeringBox.Text == ProjectNameBuilder.BuildDefault(today, "春节短片"), "输入项目名字后自动生成默认工程名称");
                    SaveScreenshot(form, screenshotDir, "ui-main-create.png");
                    topicBox.Text = "A/B:C*";
                    Application.DoEvents();
                    Check(engineeringBox.Text == ProjectNameBuilder.BuildDefault(today, "A/B:C*") && engineeringBox.Text.IndexOf('/') < 0 && engineeringBox.Text.IndexOf(':') < 0, "非法字符只在默认工程名称中被替换");
                    Check(topicBox.Text == "A/B:C*", "项目名字输入框原文不被改写");
                    engineeringBox.Text = "我的自定义工程";
                    Application.DoEvents();
                    Check(!autoBox.Checked && engineeringBox.Text == "我的自定义工程", "手动修改工程名称后自动生成关闭");
                    topicBox.Text = "新主题";
                    Application.DoEvents();
                    Check(engineeringBox.Text == "我的自定义工程", "手动修改后项目名字变化不覆盖工程名称");
                    engineeringBox.Text = "";
                    Application.DoEvents();
                    topicBox.Text = "再改主题";
                    Application.DoEvents();
                    Check(engineeringBox.Text == "" && !autoBox.Checked, "清空工程名称后保持为空且不被自动覆盖");
                    restoreButton.PerformClick();
                    Application.DoEvents();
                    Check(autoBox.Checked && engineeringBox.Text == ProjectNameBuilder.BuildDefault(DateTime.Today, "再改主题"), "恢复默认名称重新开启自动生成");
                    SaveScreenshot(form, screenshotDir, "ui-main-create.png");
                    TabControl tabs = (TabControl)Reflect(form, "tabs");
                    tabs.SelectedIndex = 1;
                    Application.DoEvents();
                    SaveVoid(form, screenshotDir, "ui-main-sync.png");
                    form.Close();
                }

                using (TemplateEditorForm editor = new TemplateEditorForm(state, store))
                {
                    editor.Show();
                    Application.DoEvents();
                    DataGridView active = (DataGridView)Reflect(editor, "activeGrid");
                    DataGridView future = (DataGridView)Reflect(editor, "futureGrid");
                    Check(active.Rows.Count == 5, "模板编辑器显示四行当前文件夹和一行新增行");
                    Check(future.Rows.Count == 8, "模板编辑器显示七行未来扩展和一行新增行");
                    Check(editor.Icon != null, "模板编辑器已应用程序图标");
                    editor.Refresh();
                    Application.DoEvents();
                    SaveScreenshot(editor, screenshotDir, "ui-editor-folders.png");
                    TabControl tabs = FindFirst<TabControl>(editor);
                    Check(tabs != null, "模板编辑器包含两个内容页签");
                    if (tabs != null)
                    {
                        tabs.SelectedIndex = 1;
                        Application.DoEvents();
                        editor.Refresh();
                        Application.DoEvents();
                        SaveScreenshot(editor, screenshotDir, "ui-editor-text.png");
                    }
                    TextBox nameBox = (TextBox)Reflect(editor, "nameBox");
                    nameBox.Text = template.Name + "（界面冒烟）";
                    MethodInfo save = typeof(TemplateEditorForm).GetMethod("SaveTemplate", BindingFlags.Instance | BindingFlags.NonPublic);
                    bool saved = (bool)save.Invoke(editor, new object[] { false });
                    Check(saved, "模板编辑器保存修改成功");
                    List<string> ignored;
                    AppState reloaded = store.Load(out ignored);
                    Check(reloaded.ActiveTemplate.Name.EndsWith("（界面冒烟）"), "模板修改写入程序状态");
                    editor.Close();
                }

                SyncEvaluation changed = TemplateSyncService.Evaluate(state);
                Check(changed.Kind == SyncKind.AppChanged, "模板保存后识别为程序侧修改");
                using (SyncPreviewForm preview = new SyncPreviewForm(state))
                {
                    preview.Show();
                    Application.DoEvents();
                    preview.Refresh();
                    Application.DoEvents();
                    Check(preview.Icon != null, "同步预览已应用程序图标");
                    SaveScreenshot(preview, screenshotDir, "ui-sync-preview.png");
                    TextBox diff = FindFirst<TextBox>(preview, delegate(TextBox box) { return box.ReadOnly && !box.WordWrap; });
                    Check(diff != null && diff.Text.Contains("程序模板"), "同步预览显示程序到样板的差异");
                    Button apply = FindFirst<Button>(preview, delegate(Button button) { return button.Text == "应用到样板目录"; });
                    Check(apply != null, "同步预览提供应用按钮");
                    if (apply != null)
                    {
                        apply.PerformClick();
                        Application.DoEvents();
                    }
                    Check(preview.SelectedAction == SyncAction.ApplyAppToDirectory, "点击应用按钮返回正确同步动作");
                    preview.Close();
                }
            }
            catch (Exception ex)
            {
                failures++;
                Console.WriteLine("界面冒烟测试异常：" + ex);
            }
            finally
            {
                try
                {
                    Directory.Delete(parent, true);
                }
                catch
                {
                }
            }
            Console.WriteLine("界面冒烟测试失败 " + failures + " 项。");
            return failures == 0 ? 0 : 1;
        }

        private static void Check(bool condition, string name)
        {
            if (condition)
            {
                Console.WriteLine("  [通过] " + name);
            }
            else
            {
                failures++;
                Console.WriteLine("  [失败] " + name);
            }
        }

        private static object Reflect(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new InvalidOperationException("找不到字段：" + fieldName);
            }
            return field.GetValue(target);
        }

        private static T FindFirst<T>(Control root) where T : Control
        {
            return FindFirst<T>(root, null);
        }

        private static T FindFirst<T>(Control root, Predicate<T> predicate) where T : Control
        {
            foreach (Control child in root.Controls)
            {
                T typed = child as T;
                if (typed != null && (predicate == null || predicate(typed)))
                {
                    return typed;
                }
                T nested = FindFirst<T>(child, predicate);
                if (nested != null)
                {
                    return nested;
                }
            }
            return null;
        }

        private static void SaveScreenshot(Form form, string directory, string fileName)
        {
            SaveVoid(form, directory, fileName);
        }

        private static void SaveVoid(Form form, string directory, string fileName)
        {
            if (string.IsNullOrEmpty(directory))
            {
                return;
            }
            try
            {
                Directory.CreateDirectory(directory);
                using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(bitmap, new Rectangle(0, 0, form.Width, form.Height));
                    bitmap.Save(Path.Combine(directory, fileName), ImageFormat.Png);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("  [提示] 截图失败：" + fileName + "：" + ex.Message);
            }
        }
    }
}
