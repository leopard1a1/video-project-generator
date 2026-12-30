using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using VideoProjectGenerator.Core;

namespace VideoProjectGenerator
{
    public enum SyncAction
    {
        None,
        ApplyAppToDirectory,
        ImportDirectoryToApp,
        ImportDirectoryAsConflictResolution,
        UpdateBaseline,
        ReconcileUsingDirectoryDraft,
        ReconcileUsingReadmeApply
    }

    public sealed class SyncPreviewForm : Form
    {
        public SyncAction SelectedAction { get; private set; }

        private readonly SyncEvaluation evaluation;
        private readonly AppState state;

        public SyncPreviewForm(AppState state)
        {
            this.state = state;
            SelectedAction = SyncAction.None;
            evaluation = TemplateSyncService.Evaluate(state);
            Text = "同步预览";
            Icon = AppIcon.Load();
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(900, 680);
            MinimumSize = new Size(720, 540);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = SystemColors.Control;
            BuildUi();
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(14, 12, 14, 12);
            root.ColumnCount = 1;
            root.RowCount = 8;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label title = new Label();
            title.AutoSize = true;
            title.Font = new Font(Font, FontStyle.Bold);
            title.Text = "样板目录同步预览";
            title.Margin = new Padding(0, 0, 0, 6);
            root.Controls.Add(title, 0, 0);

            Label status = new Label();
            status.AutoSize = true;
            status.MaximumSize = new Size(850, 0);
            status.Text = "状态：" + evaluation.Summary;
            status.Margin = new Padding(0, 0, 0, 6);
            root.Controls.Add(status, 0, 1);

            Label directory = new Label();
            directory.AutoSize = true;
            directory.MaximumSize = new Size(850, 0);
            directory.ForeColor = SystemColors.GrayText;
            directory.Text = "样板目录：" + (string.IsNullOrEmpty(state.TemplateDirectory) ? "（未关联）" : state.TemplateDirectory);
            directory.Margin = new Padding(0, 0, 0, 8);
            root.Controls.Add(directory, 0, 2);

            Label detailLabel = new Label();
            detailLabel.AutoSize = true;
            detailLabel.Text = "说明与提示";
            detailLabel.Margin = new Padding(0, 0, 0, 3);
            root.Controls.Add(detailLabel, 0, 3);

            TextBox detailBox = new TextBox();
            detailBox.Multiline = true;
            detailBox.ReadOnly = true;
            detailBox.ScrollBars = ScrollBars.Vertical;
            detailBox.WordWrap = true;
            detailBox.Dock = DockStyle.Fill;
            detailBox.BackColor = Color.White;
            detailBox.Height = 110;
            detailBox.Margin = new Padding(0, 0, 0, 10);
            detailBox.Text = BuildDetailsText();
            root.Controls.Add(detailBox, 0, 4);

            Label diffLabel = new Label();
            diffLabel.AutoSize = true;
            diffLabel.Text = "差异与影响（“-”为移除，“+”为新增，“~”为修改）";
            diffLabel.Margin = new Padding(0, 0, 0, 3);
            root.Controls.Add(diffLabel, 0, 5);

            TextBox diffBox = new TextBox();
            diffBox.Multiline = true;
            diffBox.ReadOnly = true;
            diffBox.ScrollBars = ScrollBars.Both;
            diffBox.WordWrap = false;
            diffBox.Dock = DockStyle.Fill;
            diffBox.BackColor = Color.White;
            diffBox.Font = new Font("Consolas", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            diffBox.Text = BuildDiffText();
            diffBox.Height = 260;
            root.Controls.Add(diffBox, 0, 6);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.Dock = DockStyle.Fill;
            buttons.WrapContents = true;
            buttons.Margin = new Padding(0, 12, 0, 0);
            AddStateButtons(buttons);
            root.Controls.Add(buttons, 0, 7);
            Controls.Add(root);
        }

        private string BuildDetailsText()
        {
            List<string> lines = new List<string>();
            lines.Add(evaluation.Summary);
            if (evaluation.Inspection != null)
            {
                lines.Add("扫描到的当前文件夹：" + evaluation.Inspection.ActualFolders.Count + " 个");
                foreach (string folder in evaluation.Inspection.MissingInReadme)
                {
                    lines.Add("目录中存在但说明表未列出：" + folder + "/");
                }
                foreach (string folder in evaluation.Inspection.MissingOnDisk)
                {
                    lines.Add("说明表列出但目录中不存在：" + folder + "/");
                }
                foreach (string note in evaluation.Inspection.Notes)
                {
                    lines.Add(note);
                }
                if (evaluation.Inspection.ExtraFiles.Count > 0)
                {
                    lines.Add("样板目录中的未纳入模板文件（不会复制、不会删除）：" + string.Join("、", evaluation.Inspection.ExtraFiles.ToArray()));
                }
            }
            if (evaluation.Kind == SyncKind.Unlinked || evaluation.Kind == SyncKind.DirectoryUnavailable || evaluation.Kind == SyncKind.DirectoryUnreadable)
            {
                lines.Add("请在主窗口的“模板设计与同步”页选择有效的样板目录。此状态不影响使用程序模板创建工程。");
            }
            if (evaluation.Kind == SyncKind.Consistent)
            {
                lines.Add("两侧内容一致，无需写入。");
            }
            if (evaluation.Kind == SyncKind.Inconsistent)
            {
                lines.Add("请选择处理方向：按实际目录修改程序模板，按说明表修正目录，或用当前程序模板重写样板。写样板前会备份说明.md，且不会删除非空目录。");
            }
            if (evaluation.Kind == SyncKind.Conflict)
            {
                lines.Add("冲突解决会备份被覆盖的一方；选择一侧会放弃另一侧尚未同步的模板修改。请先查看两份差异。");
            }
            if (evaluation.Kind == SyncKind.DirectoryUnreadable)
            {
                lines.Add("无法解析时不会自动覆盖说明.md。可以修复说明标记/格式，或重新选择样板目录。");
            }
            return string.Join("\r\n", lines.ToArray());
        }

        private string BuildDiffText()
        {
            TemplateDefinition baseline = state.Baseline ?? TemplateDefinition.CreateEmpty();
            if (evaluation.Kind == SyncKind.AppChanged)
            {
                List<string> lines = new List<string>();
                lines.Add("方向：程序模板 → 样板目录");
                lines.Add("");
                lines.AddRange(TemplateDiffBuilder.DescribeChanges(evaluation.Inspection.ParseResult.Template, state.ActiveTemplate));
                return FormatDiff(lines);
            }
            if (evaluation.Kind == SyncKind.DirectoryChanged)
            {
                List<string> lines = new List<string>();
                lines.Add("方向：样板目录 → 程序模板");
                lines.Add("");
                lines.AddRange(TemplateDiffBuilder.DescribeChanges(state.ActiveTemplate, evaluation.Inspection.ParseResult.Template));
                return FormatDiff(lines);
            }
            if (evaluation.Kind == SyncKind.Conflict)
            {
                List<string> lines = new List<string>();
                lines.Add("【基线 → 程序侧修改】");
                lines.AddRange(TemplateDiffBuilder.DescribeChanges(baseline, state.ActiveTemplate));
                lines.Add("");
                lines.Add("【基线 → 样板目录修改】");
                lines.AddRange(TemplateDiffBuilder.DescribeChanges(baseline, evaluation.Inspection.ParseResult.Template));
                return FormatDiff(lines);
            }
            if (evaluation.Kind == SyncKind.Inconsistent)
            {
                List<string> lines = new List<string>();
                lines.Add("样板目录与说明表不一致。");
                lines.Add("");
                lines.Add("以实际目录为准：将打开编辑器，新增目录的用途需要你补全后才能保存。");
                lines.Add("以说明表为准：将按说明表补建缺失目录、移除多余的空目录并重写说明.md。");
                lines.Add("以程序模板为准：用当前程序模板重写样板目录的说明.md，并移除模板中不存在的空目录。");
                lines.Add("所有方向都会在写样板前备份原说明.md；非空目录或同名文件冲突会阻止写入。");
                return FormatDiff(lines);
            }
            if (evaluation.Kind == SyncKind.BothChangedSame)
            {
                return "两侧修改后的内容已经一致，只需确认更新同步基线，不会写入样板目录。";
            }
            return "没有可显示的差异。";
        }

        private string FormatDiff(List<string> lines)
        {
            if (lines.Count == 0)
            {
                return "没有差异。";
            }
            return string.Join("\r\n", lines.ToArray());
        }

        private void AddStateButtons(FlowLayoutPanel buttons)
        {
            if (evaluation.Kind == SyncKind.AppChanged)
            {
                AddActionButton(buttons, "应用到样板目录", SyncAction.ApplyAppToDirectory, true);
            }
            else if (evaluation.Kind == SyncKind.DirectoryChanged)
            {
                AddActionButton(buttons, "导入到程序模板", SyncAction.ImportDirectoryToApp, true);
            }
            else if (evaluation.Kind == SyncKind.Conflict)
            {
                AddActionButton(buttons, "以程序为准：应用到样板目录", SyncAction.ApplyAppToDirectory, false);
                AddActionButton(buttons, "以样板为准：导入到程序模板", SyncAction.ImportDirectoryAsConflictResolution, false);
            }
            else if (evaluation.Kind == SyncKind.BothChangedSame)
            {
                AddActionButton(buttons, "确认一致并更新基线", SyncAction.UpdateBaseline, true);
            }
            else if (evaluation.Kind == SyncKind.Inconsistent)
            {
                AddActionButton(buttons, "以实际目录为准：编辑草稿", SyncAction.ReconcileUsingDirectoryDraft, false);
                AddActionButton(buttons, "以说明表为准：修正样板目录", SyncAction.ReconcileUsingReadmeApply, false);
                AddActionButton(buttons, "用当前程序模板修正样板目录", SyncAction.ApplyAppToDirectory, false);
            }
            Button cancel = new Button();
            cancel.Text = "关闭";
            cancel.AutoSize = true;
            cancel.MinimumSize = new Size(90, 34);
            cancel.Margin = new Padding(8, 0, 0, 0);
            cancel.Click += delegate
            {
                SelectedAction = SyncAction.None;
                DialogResult = DialogResult.Cancel;
                Close();
            };
            buttons.Controls.Add(cancel);
        }

        private void AddActionButton(FlowLayoutPanel buttons, string text, SyncAction action, bool primary)
        {
            Button button = new Button();
            button.Text = text;
            button.AutoSize = true;
            button.MinimumSize = new Size(170, 34);
            button.Margin = new Padding(0, 0, 8, 6);
            if (primary)
            {
                button.Font = new Font(Font, FontStyle.Bold);
            }
            button.Click += delegate
            {
                SelectedAction = action;
                DialogResult = DialogResult.OK;
                Close();
            };
            buttons.Controls.Add(button);
        }
    }
}
