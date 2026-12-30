using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using VideoProjectGenerator.Core;

namespace VideoProjectGenerator
{
    public sealed class TemplateEditorForm : Form
    {
        private readonly AppState state;
        private readonly AppStateStore store;
        private readonly TemplateDefinition initialModel;
        private bool loading;
        private bool dirty;

        private TextBox nameBox;
        private TextBox titleBox;
        private TextBox readmeDescriptionBox;
        private TextBox introBox;
        private TextBox notesBox;
        private TextBox conventionsBox;
        private TextBox maintenanceBox;
        private TextBox manualBeforeBox;
        private TextBox manualAfterBox;
        private DataGridView activeGrid;
        private DataGridView futureGrid;

        public event EventHandler TemplateSaved;

        public TemplateEditorForm(AppState state, AppStateStore store)
            : this(state, store, null)
        {
        }

        public TemplateEditorForm(AppState state, AppStateStore store, TemplateDefinition draft)
        {
            this.state = state;
            this.store = store;
            this.initialModel = draft != null ? draft.Clone() : state.ActiveTemplate.Clone();
            TemplateNormalizer.Normalize(this.initialModel);
            Text = "模板编辑器";
            Icon = AppIcon.Load();
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(980, 720);
            MinimumSize = new Size(820, 600);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = SystemColors.Control;
            BuildUi();
            LoadModel(this.initialModel);
            dirty = draft != null;
            FormClosing += TemplateEditorForm_FormClosing;
        }

        private void BuildUi()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12, 10, 12, 10);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label hint = new Label();
            hint.AutoSize = true;
            hint.MaximumSize = new Size(920, 0);
            hint.ForeColor = SystemColors.GrayText;
            hint.Text = "编辑器中的内容属于程序侧模板。保存只更新程序状态，不会写入样板目录；与样板目录的差异在“查看差异并应用”中预览确认。多级文件夹必须同时列出上级目录。";
            hint.Margin = new Padding(0, 0, 0, 8);
            root.Controls.Add(hint, 0, 0);

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            TabPage foldersPage = new TabPage("文件夹与未来扩展");
            TabPage textPage = new TabPage("标题、说明与规则");
            foldersPage.UseVisualStyleBackColor = true;
            textPage.UseVisualStyleBackColor = true;
            tabs.TabPages.Add(foldersPage);
            tabs.TabPages.Add(textPage);
            BuildFoldersPage(foldersPage);
            BuildTextPage(textPage);
            root.Controls.Add(tabs, 0, 1);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.Dock = DockStyle.Fill;
            buttons.WrapContents = false;
            buttons.Margin = new Padding(0, 10, 0, 0);
            Button previewButton = CreateButton("预览说明.md", 130);
            previewButton.Click += delegate { PreviewDocument(); };
            buttons.Controls.Add(previewButton);
            Button restoreButton = CreateButton("恢复内置模板", 130);
            restoreButton.Margin = new Padding(8, 0, 0, 0);
            restoreButton.Click += RestoreBuiltIn_Click;
            buttons.Controls.Add(restoreButton);
            Button saveButton = CreateButton("保存模板", 110);
            saveButton.Margin = new Padding(26, 0, 0, 0);
            saveButton.Click += delegate { SaveTemplate(true); };
            buttons.Controls.Add(saveButton);
            Button closeButton = CreateButton("关闭", 90);
            closeButton.Margin = new Padding(8, 0, 0, 0);
            closeButton.Click += delegate { Close(); };
            buttons.Controls.Add(closeButton);
            root.Controls.Add(buttons, 0, 2);
            Controls.Add(root);
        }

        private Button CreateButton(string text, int width)
        {
            Button button = new Button();
            button.Text = text;
            button.AutoSize = true;
            button.MinimumSize = new Size(width, 34);
            button.UseVisualStyleBackColor = true;
            return button;
        }

        private void BuildFoldersPage(TabPage page)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(8, 8, 8, 8);
            layout.ColumnCount = 1;
            layout.RowCount = 6;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label activeLabel = new Label();
            activeLabel.AutoSize = true;
            activeLabel.Text = "当前启用的文件夹（会在新工程中创建；上级目录也必须列在表中）";
            activeLabel.Margin = new Padding(0, 0, 0, 4);
            layout.Controls.Add(activeLabel, 0, 0);

            activeGrid = CreateGrid();
            DataGridViewTextBoxColumn activePath = new DataGridViewTextBoxColumn();
            activePath.HeaderText = "相对路径（如 Img 或 Img/Thumbs）";
            activePath.Name = "Path";
            activePath.FillWeight = 32F;
            DataGridViewTextBoxColumn activeDesc = new DataGridViewTextBoxColumn();
            activeDesc.HeaderText = "用途描述（必填）";
            activeDesc.Name = "Description";
            activeDesc.FillWeight = 68F;
            activeGrid.Columns.Add(activePath);
            activeGrid.Columns.Add(activeDesc);
            activeGrid.CellValueChanged += delegate { MarkDirty(); };
            activeGrid.RowsRemoved += delegate { MarkDirty(); };
            layout.Controls.Add(activeGrid, 0, 1);

            FlowLayoutPanel activeButtons = new FlowLayoutPanel();
            activeButtons.AutoSize = true;
            activeButtons.Dock = DockStyle.Fill;
            activeButtons.Margin = new Padding(0, 4, 0, 10);
            Button removeActive = CreateButton("删除选中的当前文件夹行", 190);
            removeActive.Click += delegate { RemoveSelectedRows(activeGrid); };
            activeButtons.Controls.Add(removeActive);
            Label addHint = new Label();
            addHint.AutoSize = true;
            addHint.ForeColor = SystemColors.GrayText;
            addHint.Text = "在表格最后一行直接输入即可新增；双击单元格编辑。";
            addHint.Margin = new Padding(10, 9, 0, 0);
            activeButtons.Controls.Add(addHint);
            layout.Controls.Add(activeButtons, 0, 2);

            Label futureLabel = new Label();
            futureLabel.AutoSize = true;
            futureLabel.Text = "以后可能用到的扩展（只写入说明，不会创建目录）";
            futureLabel.Margin = new Padding(0, 0, 0, 4);
            layout.Controls.Add(futureLabel, 0, 3);

            futureGrid = CreateGrid();
            DataGridViewTextBoxColumn futureName = new DataGridViewTextBoxColumn();
            futureName.HeaderText = "可选目录";
            futureName.Name = "Name";
            futureName.FillWeight = 24F;
            DataGridViewTextBoxColumn futureDesc = new DataGridViewTextBoxColumn();
            futureDesc.HeaderText = "以后适合放什么（必填）";
            futureDesc.Name = "Description";
            futureDesc.FillWeight = 43F;
            DataGridViewTextBoxColumn futureWhen = new DataGridViewTextBoxColumn();
            futureWhen.HeaderText = "何时添加（必填）";
            futureWhen.Name = "When";
            futureWhen.FillWeight = 33F;
            futureGrid.Columns.Add(futureName);
            futureGrid.Columns.Add(futureDesc);
            futureGrid.Columns.Add(futureWhen);
            futureGrid.CellValueChanged += delegate { MarkDirty(); };
            futureGrid.RowsRemoved += delegate { MarkDirty(); };
            layout.Controls.Add(futureGrid, 0, 4);

            FlowLayoutPanel futureButtons = new FlowLayoutPanel();
            futureButtons.AutoSize = true;
            futureButtons.Dock = DockStyle.Fill;
            futureButtons.Margin = new Padding(0, 4, 0, 0);
            Button removeFuture = CreateButton("删除选中的未来扩展行", 180);
            removeFuture.Click += delegate { RemoveSelectedRows(futureGrid); };
            futureButtons.Controls.Add(removeFuture);
            layout.Controls.Add(futureButtons, 0, 5);

            page.Controls.Add(layout);
        }

        private DataGridView CreateGrid()
        {
            DataGridView grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.White;
            grid.AllowUserToAddRows = true;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = true;
            grid.EditMode = DataGridViewEditMode.EditOnEnter;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            return grid;
        }

        private void BuildTextPage(TabPage page)
        {
            Panel scroll = new Panel();
            scroll.Dock = DockStyle.Fill;
            scroll.AutoScroll = true;
            TableLayoutPanel fields = new TableLayoutPanel();
            fields.Dock = DockStyle.Top;
            fields.AutoSize = true;
            fields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            fields.ColumnCount = 1;
            fields.Padding = new Padding(8, 8, 8, 8);
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            nameBox = AddSingleField(fields, "模板名称（用于程序内显示和结构树根名称）", 80);
            titleBox = AddSingleField(fields, "文档标题（Markdown 一级标题）", 100);
            readmeDescriptionBox = AddSingleField(fields, "说明.md 自身的用途描述（写入作用表最后一行）", 120);
            introBox = AddMultilineField(fields, "简介（段落之间空一行）", 82);
            notesBox = AddMultilineField(fields, "补充约定（每行一条，不需要写开头的横线）", 90);
            conventionsBox = AddMultilineField(fields, "使用和整理约定（每行一条）", 95);
            maintenanceBox = AddMultilineField(fields, "维护约定（每行一条）", 80);
            manualBeforeBox = AddMultilineField(fields, "受管区块前的手工正文（不受程序管理，会原样保留）", 58);
            manualAfterBox = AddMultilineField(fields, "受管区块后的手工正文（不受程序管理，会原样保留）", 58);
            scroll.Controls.Add(fields);
            page.Controls.Add(scroll);
        }

        private TextBox AddSingleField(TableLayoutPanel fields, string labelText, int widthHint)
        {
            Label label = new Label();
            label.AutoSize = true;
            label.Text = labelText;
            label.Margin = new Padding(0, 8, 0, 3);
            fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fields.Controls.Add(label);
            TextBox box = new TextBox();
            box.Dock = DockStyle.Fill;
            box.Margin = new Padding(0, 0, 0, 4);
            box.TextChanged += delegate { MarkDirty(); };
            fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fields.Controls.Add(box);
            return box;
        }

        private TextBox AddMultilineField(TableLayoutPanel fields, string labelText, int height)
        {
            Label label = new Label();
            label.AutoSize = true;
            label.Text = labelText;
            label.Margin = new Padding(0, 8, 0, 3);
            fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fields.Controls.Add(label);
            TextBox box = new TextBox();
            box.Multiline = true;
            box.AcceptsReturn = true;
            box.ScrollBars = ScrollBars.Vertical;
            box.Height = height;
            box.Dock = DockStyle.Fill;
            box.Margin = new Padding(0, 0, 0, 4);
            box.TextChanged += delegate { MarkDirty(); };
            fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fields.Controls.Add(box);
            return box;
        }

        private void MarkDirty()
        {
            if (!loading)
            {
                dirty = true;
            }
        }

        private void LoadModel(TemplateDefinition model)
        {
            loading = true;
            try
            {
                nameBox.Text = model.Name ?? "";
                titleBox.Text = model.Title ?? "";
                readmeDescriptionBox.Text = model.ReadmeDescription ?? "";
                introBox.Text = JoinLines(model.Intro, Environment.NewLine + Environment.NewLine);
                notesBox.Text = JoinLines(model.AdditionalNotes, Environment.NewLine);
                conventionsBox.Text = JoinLines(model.Conventions, Environment.NewLine);
                maintenanceBox.Text = JoinLines(model.Maintenance, Environment.NewLine);
                manualBeforeBox.Text = model.ManualBefore ?? "";
                manualAfterBox.Text = model.ManualAfter ?? "";
                activeGrid.Rows.Clear();
                foreach (FolderSpec folder in model.ActiveFolders)
                {
                    activeGrid.Rows.Add(folder.Path ?? "", folder.Description ?? "");
                }
                futureGrid.Rows.Clear();
                foreach (FutureFolderSpec future in model.FutureFolders)
                {
                    futureGrid.Rows.Add(future.Name ?? "", future.Description ?? "", future.When ?? "");
                }
                activeGrid.CurrentCell = null;
                futureGrid.CurrentCell = null;
            }
            finally
            {
                loading = false;
            }
        }

        private string JoinLines(List<string> values, string separator)
        {
            if (values == null || values.Count == 0)
            {
                return "";
            }
            return string.Join(separator, values.ToArray());
        }

        private void RemoveSelectedRows(DataGridView grid)
        {
            List<DataGridViewRow> selected = new List<DataGridViewRow>();
            foreach (DataGridViewRow row in grid.SelectedRows)
            {
                if (!row.IsNewRow)
                {
                    selected.Add(row);
                }
            }
            if (selected.Count == 0 && grid.CurrentRow != null && !grid.CurrentRow.IsNewRow)
            {
                selected.Add(grid.CurrentRow);
            }
            if (selected.Count == 0)
            {
                return;
            }
            loading = true;
            try
            {
                foreach (DataGridViewRow row in selected)
                {
                    if (row.DataGridView == grid)
                    {
                        grid.Rows.Remove(row);
                    }
                }
            }
            finally
            {
                loading = false;
            }
            MarkDirty();
        }

        private TemplateDefinition BuildModel()
        {
            TemplateDefinition model = TemplateDefinition.CreateEmpty();
            model.Name = nameBox.Text;
            model.Title = titleBox.Text;
            model.ReadmeDescription = readmeDescriptionBox.Text;
            model.Intro = SplitParagraphs(introBox.Text);
            model.AdditionalNotes = SplitLines(notesBox.Text);
            model.Conventions = SplitLines(conventionsBox.Text);
            model.Maintenance = SplitLines(maintenanceBox.Text);
            model.ManualBefore = manualBeforeBox.Text;
            model.ManualAfter = manualAfterBox.Text;
            model.ActiveFolders = ReadFolders(activeGrid, true);
            model.FutureFolders = ReadFuture(futureGrid);
            TemplateNormalizer.Normalize(model);
            return model;
        }

        private List<FolderSpec> ReadFolders(DataGridView grid, bool twoColumns)
        {
            List<FolderSpec> result = new List<FolderSpec>();
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }
                string path = CellText(row, 0);
                string description = CellText(row, 1);
                if (path.Length == 0 && description.Length == 0)
                {
                    continue;
                }
                FolderSpec folder = new FolderSpec();
                folder.Path = path;
                folder.Description = description;
                result.Add(folder);
            }
            return result;
        }

        private List<FutureFolderSpec> ReadFuture(DataGridView grid)
        {
            List<FutureFolderSpec> result = new List<FutureFolderSpec>();
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }
                string name = CellText(row, 0);
                string description = CellText(row, 1);
                string when = CellText(row, 2);
                if (name.Length == 0 && description.Length == 0 && when.Length == 0)
                {
                    continue;
                }
                FutureFolderSpec future = new FutureFolderSpec();
                future.Name = name;
                future.Description = description;
                future.When = when;
                result.Add(future);
            }
            return result;
        }

        private string CellText(DataGridViewRow row, int index)
        {
            object value = row.Cells[index].Value;
            return value == null ? "" : Convert.ToString(value).Trim();
        }

        private List<string> SplitLines(string text)
        {
            List<string> result = new List<string>();
            string normalized = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
            foreach (string raw in normalized.Split('\n'))
            {
                string value = raw.Trim();
                if (value.IndexOf('-') == 0 && value.Length > 1 && value[1] == ' ')
                {
                    value = value.Substring(2).Trim();
                }
                if (value.Length > 0)
                {
                    result.Add(value);
                }
            }
            return result;
        }

        private List<string> SplitParagraphs(string text)
        {
            List<string> result = new List<string>();
            string normalized = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
            System.Text.StringBuilder current = new System.Text.StringBuilder();
            foreach (string raw in normalized.Split('\n'))
            {
                if (raw.Trim().Length == 0)
                {
                    if (current.Length > 0)
                    {
                        result.Add(current.ToString().Trim());
                        current.Length = 0;
                    }
                }
                else
                {
                    if (current.Length > 0)
                    {
                        current.Append('\n');
                    }
                    current.Append(raw.TrimEnd());
                }
            }
            if (current.Length > 0)
            {
                result.Add(current.ToString().Trim());
            }
            return result;
        }

        private void PreviewDocument()
        {
            TemplateDefinition model = BuildModel();
            List<string> errors = TemplateValidator.Validate(model);
            if (errors.Count > 0)
            {
                ShowErrors("预览失败，模板还不完整", errors);
                return;
            }
            string markdown = MarkdownTemplateCodec.Render(model);
            using (MarkdownPreviewForm preview = new MarkdownPreviewForm(markdown))
            {
                preview.ShowDialog(this);
            }
        }

        private void RestoreBuiltIn_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("将编辑器内容替换为内置默认模板？\n只有再次点击“保存模板”才会改动当前活动模板。", "恢复内置模板", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }
            try
            {
                LoadModel(DefaultTemplate.Load());
                dirty = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("读取内置模板失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool SaveTemplate(bool announce)
        {
            TemplateDefinition model = BuildModel();
            List<string> errors = TemplateValidator.Validate(model);
            if (errors.Count > 0)
            {
                ShowErrors("保存失败，请先修正以下问题", errors);
                return false;
            }
            try
            {
                state.ActiveTemplate = model;
                store.Save(state);
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存模板失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            dirty = false;
            if (TemplateSaved != null)
            {
                TemplateSaved(this, EventArgs.Empty);
            }
            if (announce)
            {
                MessageBox.Show("模板已保存到程序侧。\n与样板目录的同步请在主窗口的“模板设计与同步”页预览确认。", "已保存", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return true;
        }

        private void ShowErrors(string title, List<string> errors)
        {
            string message = title + "：\n\n- " + string.Join("\n- ", errors.ToArray());
            MessageBox.Show(message, "模板校验", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void TemplateEditorForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!dirty)
            {
                return;
            }
            DialogResult result = MessageBox.Show("模板有未保存的修改，是否保存后关闭？", "未保存的修改", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (result == DialogResult.Cancel)
            {
                e.Cancel = true;
            }
            else if (result == DialogResult.Yes)
            {
                if (!SaveTemplate(false))
                {
                    e.Cancel = true;
                }
            }
        }
    }

    internal sealed class MarkdownPreviewForm : Form
    {
        public MarkdownPreviewForm(string markdown)
        {
            Text = "说明.md 预览";
            Icon = AppIcon.Load();
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(900, 680);
            MinimumSize = new Size(640, 480);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            AutoScaleMode = AutoScaleMode.Dpi;
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(10);
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            TextBox text = new TextBox();
            text.Multiline = true;
            text.ReadOnly = true;
            text.ScrollBars = ScrollBars.Vertical;
            text.WordWrap = true;
            text.Dock = DockStyle.Fill;
            text.BackColor = Color.White;
            text.Text = markdown;
            layout.Controls.Add(text, 0, 0);
            Button close = new Button();
            close.Text = "关闭";
            close.AutoSize = true;
            close.MinimumSize = new Size(90, 32);
            close.Anchor = AnchorStyles.Right;
            close.Margin = new Padding(0, 8, 0, 0);
            close.Click += delegate { Close(); };
            layout.Controls.Add(close, 0, 1);
            Controls.Add(layout);
        }
    }
}
