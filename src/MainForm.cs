using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using VideoProjectGenerator.Core;

namespace VideoProjectGenerator
{
    public sealed class MainForm : Form
    {
        private readonly AppStateStore store;
        private AppState state;
        private List<string> loadWarnings;
        private SyncEvaluation evaluation;

        private TabControl tabs;
        private Label templateInfoLabel;
        private TextBox projectTopicBox;
        private TextBox engineeringNameBox;
        private CheckBox autoNameCheckBox;
        private Button restoreDefaultNameButton;
        private bool updatingEngineeringName;
        private DateTime lastAutoDate;
        private TextBox locationBox;
        private Button browseButton;
        private Button createButton;
        private Button openLastButton;
        private Label targetLabel;
        private TreeView previewTree;
        private Label createStatusLabel;
        private string lastCreatedPath;

        private Label syncDirectoryLabel;
        private Label syncStatusLabel;
        private Label syncSummaryLabel;
        private Button chooseDirectoryButton;
        private Button refreshButton;
        private Button syncPreviewButton;
        private TrayIconController tray;

        public MainForm()
            : this(new AppStateStore(null))
        {
        }

        internal MainForm(AppStateStore store)
        {
            this.store = store;
            Version version = typeof(MainForm).Assembly.GetName().Version;
            Text = "视频工程创建器 " + version.Major + "." + version.Minor + "." + version.Build;
            Icon = AppIcon.Load();
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(900, 650);
            MinimumSize = new Size(760, 600);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = SystemColors.Control;
            BuildLayout();
            Load += MainForm_Load;
            Activated += delegate
            {
                if (autoNameCheckBox != null && autoNameCheckBox.Checked && DateTime.Today != lastAutoDate)
                {
                    ApplyDefaultEngineeringName();
                    UpdateTargetPreview();
                }
            };
        }

        internal TrayIconController Tray
        {
            get { return tray; }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (tray != null)
            {
                return;
            }
            TrayIconController created = null;
            try
            {
                created = new TrayIconController(this, "视频工程创建器", AppIcon.Load());
                created.Show();
                tray = created;
            }
            catch (Exception ex)
            {
                if (created != null)
                {
                    created.Dispose();
                }
                tray = null;
                try
                {
                    MessageBox.Show(
                        "系统托盘图标初始化失败：" + ex.Message + "\n\n请尝试重新启动程序；如果问题持续出现，请反馈此错误信息。",
                        "视频工程创建器",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                catch
                {
                }
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            DisposeTray();
            base.OnFormClosed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeTray();
            }
            base.Dispose(disposing);
        }

        private void DisposeTray()
        {
            if (tray != null)
            {
                tray.Dispose();
                tray = null;
            }
        }

        private void BuildLayout()
        {
            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            TabPage createPage = new TabPage("创建工程");
            TabPage templatePage = new TabPage("模板设计与同步");
            createPage.UseVisualStyleBackColor = true;
            templatePage.UseVisualStyleBackColor = true;
            tabs.TabPages.Add(createPage);
            tabs.TabPages.Add(templatePage);
            BuildCreatePage(createPage);
            BuildTemplatePage(templatePage);
            Controls.Add(tabs);
        }

        private void BuildCreatePage(TabPage page)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(16, 14, 16, 12);
            layout.ColumnCount = 2;
            layout.RowCount = 10;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            templateInfoLabel = new Label();
            templateInfoLabel.AutoSize = true;
            templateInfoLabel.MaximumSize = new Size(820, 0);
            templateInfoLabel.ForeColor = SystemColors.GrayText;
            templateInfoLabel.Margin = new Padding(0, 0, 0, 12);
            layout.Controls.Add(templateInfoLabel, 0, 0);
            layout.SetColumnSpan(templateInfoLabel, 2);

            Label projectTopicLabel = new Label();
            projectTopicLabel.Text = "项目名字：";
            projectTopicLabel.AutoSize = true;
            projectTopicLabel.Anchor = AnchorStyles.Left;
            projectTopicLabel.Margin = new Padding(0, 7, 10, 8);
            layout.Controls.Add(projectTopicLabel, 0, 1);

            projectTopicBox = new TextBox();
            projectTopicBox.Dock = DockStyle.Fill;
            projectTopicBox.Margin = new Padding(0, 4, 0, 8);
            projectTopicBox.TextChanged += ProjectTopicBox_TextChanged;
            layout.Controls.Add(projectTopicBox, 1, 1);

            Label nameLabel = new Label();
            nameLabel.Text = "工程名称：";
            nameLabel.AutoSize = true;
            nameLabel.Anchor = AnchorStyles.Left;
            nameLabel.Margin = new Padding(0, 7, 10, 8);
            layout.Controls.Add(nameLabel, 0, 2);

            engineeringNameBox = new TextBox();
            engineeringNameBox.Dock = DockStyle.Fill;
            engineeringNameBox.Margin = new Padding(0, 4, 0, 8);
            engineeringNameBox.TextChanged += EngineeringNameBox_TextChanged;
            layout.Controls.Add(engineeringNameBox, 1, 2);

            FlowLayoutPanel nameOptions = new FlowLayoutPanel();
            nameOptions.AutoSize = true;
            nameOptions.Dock = DockStyle.Fill;
            nameOptions.WrapContents = true;
            nameOptions.Margin = new Padding(0, 0, 0, 8);
            autoNameCheckBox = new CheckBox();
            autoNameCheckBox.Text = "自动生成工程名称";
            autoNameCheckBox.AutoSize = true;
            autoNameCheckBox.Checked = true;
            autoNameCheckBox.Margin = new Padding(0, 5, 10, 0);
            autoNameCheckBox.CheckedChanged += AutoNameCheckBox_CheckedChanged;
            nameOptions.Controls.Add(autoNameCheckBox);
            restoreDefaultNameButton = new Button();
            restoreDefaultNameButton.Text = "恢复默认名称";
            restoreDefaultNameButton.AutoSize = true;
            restoreDefaultNameButton.MinimumSize = new Size(110, 28);
            restoreDefaultNameButton.Margin = new Padding(0, 0, 10, 0);
            restoreDefaultNameButton.Click += RestoreDefaultNameButton_Click;
            nameOptions.Controls.Add(restoreDefaultNameButton);
            Label nameHint = new Label();
            nameHint.AutoSize = true;
            nameHint.ForeColor = SystemColors.GrayText;
            nameHint.Text = "默认：Video_yyyyMMdd_项目名字；可直接修改或清空工程名称。";
            nameHint.Margin = new Padding(0, 7, 0, 0);
            nameOptions.Controls.Add(nameHint);
            layout.Controls.Add(nameOptions, 1, 3);

            Label locationLabel = new Label();
            locationLabel.Text = "保存位置：";
            locationLabel.AutoSize = true;
            locationLabel.Anchor = AnchorStyles.Left;
            locationLabel.Margin = new Padding(0, 7, 10, 8);
            layout.Controls.Add(locationLabel, 0, 4);

            TableLayoutPanel locationPanel = new TableLayoutPanel();
            locationPanel.Dock = DockStyle.Fill;
            locationPanel.AutoSize = true;
            locationPanel.ColumnCount = 2;
            locationPanel.RowCount = 1;
            locationPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            locationPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            locationPanel.Margin = new Padding(0, 0, 0, 8);
            locationBox = new TextBox();
            locationBox.Dock = DockStyle.Fill;
            locationBox.Margin = new Padding(0, 4, 8, 0);
            locationBox.TextChanged += delegate { UpdateTargetPreview(); };
            locationPanel.Controls.Add(locationBox, 0, 0);
            browseButton = new Button();
            browseButton.Text = "浏览…";
            browseButton.AutoSize = true;
            browseButton.MinimumSize = new Size(88, 30);
            browseButton.Margin = new Padding(0, 0, 0, 0);
            browseButton.Click += BrowseButton_Click;
            locationPanel.Controls.Add(browseButton, 1, 0);
            layout.Controls.Add(locationPanel, 1, 4);

            targetLabel = new Label();
            targetLabel.AutoSize = true;
            targetLabel.MaximumSize = new Size(820, 0);
            targetLabel.ForeColor = SystemColors.GrayText;
            targetLabel.Margin = new Padding(0, 0, 0, 10);
            layout.Controls.Add(targetLabel, 0, 5);
            layout.SetColumnSpan(targetLabel, 2);

            Label treeLabel = new Label();
            treeLabel.Text = "将创建的目录结构（未来扩展仅供参考，不会预先创建）：";
            treeLabel.AutoSize = true;
            treeLabel.Margin = new Padding(0, 0, 0, 6);
            layout.Controls.Add(treeLabel, 0, 6);
            layout.SetColumnSpan(treeLabel, 2);

            previewTree = new TreeView();
            previewTree.Dock = DockStyle.Fill;
            previewTree.HideSelection = false;
            previewTree.ShowLines = true;
            previewTree.ShowRootLines = true;
            previewTree.ShowPlusMinus = false;
            previewTree.FullRowSelect = true;
            previewTree.BackColor = Color.White;
            previewTree.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            previewTree.Margin = new Padding(0, 0, 0, 10);
            layout.Controls.Add(previewTree, 0, 7);
            layout.SetColumnSpan(previewTree, 2);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.Dock = DockStyle.Fill;
            buttons.WrapContents = false;
            buttons.Margin = new Padding(0, 0, 0, 6);
            createButton = new Button();
            createButton.Text = "创建工程";
            createButton.AutoSize = true;
            createButton.MinimumSize = new Size(120, 34);
            createButton.Margin = new Padding(0, 0, 10, 0);
            createButton.Click += CreateButton_Click;
            buttons.Controls.Add(createButton);
            openLastButton = new Button();
            openLastButton.Text = "打开上次创建的工程";
            openLastButton.AutoSize = true;
            openLastButton.MinimumSize = new Size(150, 34);
            openLastButton.Enabled = false;
            openLastButton.Click += OpenLastButton_Click;
            buttons.Controls.Add(openLastButton);
            layout.Controls.Add(buttons, 0, 8);
            layout.SetColumnSpan(buttons, 2);

            createStatusLabel = new Label();
            createStatusLabel.AutoSize = true;
            createStatusLabel.MaximumSize = new Size(820, 0);
            createStatusLabel.ForeColor = SystemColors.GrayText;
            createStatusLabel.Text = "请输入工程名称并选择保存位置。";
            layout.Controls.Add(createStatusLabel, 0, 9);
            layout.SetColumnSpan(createStatusLabel, 2);

            page.Controls.Add(layout);
        }

        private void BuildTemplatePage(TabPage page)
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(16, 14, 16, 12);
            layout.ColumnCount = 1;
            layout.RowCount = 10;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label heading = new Label();
            heading.Text = "活动模板与样板目录";
            heading.AutoSize = true;
            heading.Font = new Font(Font, FontStyle.Bold);
            heading.Margin = new Padding(0, 0, 0, 8);
            layout.Controls.Add(heading, 0, 0);

            Label explanation = new Label();
            explanation.AutoSize = true;
            explanation.MaximumSize = new Size(820, 0);
            explanation.Text = "程序维护一套活动模板，可在编辑器里增删文件夹、填写用途和规则，并由这些描述生成说明.md。样板目录可以独立手工修改；任一侧变化都要先预览并由你确认，程序不会自动覆盖。非空目录不会被删除，不相关文件不会被复制到新工程。";
            explanation.ForeColor = SystemColors.GrayText;
            explanation.Margin = new Padding(0, 0, 0, 12);
            layout.Controls.Add(explanation, 0, 1);

            FlowLayoutPanel editorButtons = new FlowLayoutPanel();
            editorButtons.AutoSize = true;
            editorButtons.Dock = DockStyle.Fill;
            editorButtons.WrapContents = false;
            editorButtons.Margin = new Padding(0, 0, 0, 12);
            Button editButton = new Button();
            editButton.Text = "打开模板编辑器…";
            editButton.AutoSize = true;
            editButton.MinimumSize = new Size(150, 34);
            editButton.Click += EditTemplateButton_Click;
            editorButtons.Controls.Add(editButton);
            layout.Controls.Add(editorButtons, 0, 2);

            syncDirectoryLabel = new Label();
            syncDirectoryLabel.AutoSize = true;
            syncDirectoryLabel.MaximumSize = new Size(820, 0);
            syncDirectoryLabel.Margin = new Padding(0, 0, 0, 6);
            layout.Controls.Add(syncDirectoryLabel, 0, 3);

            syncStatusLabel = new Label();
            syncStatusLabel.AutoSize = true;
            syncStatusLabel.MaximumSize = new Size(820, 0);
            syncStatusLabel.Font = new Font(Font, FontStyle.Bold);
            syncStatusLabel.Margin = new Padding(0, 0, 0, 4);
            layout.Controls.Add(syncStatusLabel, 0, 4);

            syncSummaryLabel = new Label();
            syncSummaryLabel.AutoSize = true;
            syncSummaryLabel.MaximumSize = new Size(820, 0);
            syncSummaryLabel.Margin = new Padding(0, 0, 0, 10);
            layout.Controls.Add(syncSummaryLabel, 0, 5);

            FlowLayoutPanel syncButtons = new FlowLayoutPanel();
            syncButtons.AutoSize = true;
            syncButtons.Dock = DockStyle.Fill;
            syncButtons.WrapContents = true;
            syncButtons.Margin = new Padding(0, 0, 0, 12);
            chooseDirectoryButton = new Button();
            chooseDirectoryButton.Text = "选择样板目录…";
            chooseDirectoryButton.AutoSize = true;
            chooseDirectoryButton.MinimumSize = new Size(130, 34);
            chooseDirectoryButton.Margin = new Padding(0, 0, 8, 0);
            chooseDirectoryButton.Click += ChooseDirectoryButton_Click;
            syncButtons.Controls.Add(chooseDirectoryButton);
            refreshButton = new Button();
            refreshButton.Text = "刷新检测";
            refreshButton.AutoSize = true;
            refreshButton.MinimumSize = new Size(100, 34);
            refreshButton.Margin = new Padding(0, 0, 8, 0);
            refreshButton.Click += delegate { RefreshUi(); };
            syncButtons.Controls.Add(refreshButton);
            syncPreviewButton = new Button();
            syncPreviewButton.Text = "查看差异并应用…";
            syncPreviewButton.AutoSize = true;
            syncPreviewButton.MinimumSize = new Size(150, 34);
            syncPreviewButton.Click += SyncPreviewButton_Click;
            syncButtons.Controls.Add(syncPreviewButton);
            layout.Controls.Add(syncButtons, 0, 6);

            Label rulesLabel = new Label();
            rulesLabel.AutoSize = true;
            rulesLabel.MaximumSize = new Size(820, 0);
            rulesLabel.ForeColor = SystemColors.GrayText;
            rulesLabel.Text = "说明.md 包含不可见的受管区块标记。标记内的标准章节由程序读取和生成；标记外的文字属于手工正文，会原样保留。程序编辑器保存的是程序侧模板；写入 E 盘或其他样板目录前需要预览确认，并自动备份旧说明.md。";
            rulesLabel.Margin = new Padding(0, 0, 0, 10);
            layout.Controls.Add(rulesLabel, 0, 7);

            Label dataLabel = new Label();
            dataLabel.AutoSize = true;
            dataLabel.MaximumSize = new Size(820, 0);
            dataLabel.ForeColor = SystemColors.GrayText;
            dataLabel.Text = "程序状态与备份保存在本机：" + store.DataDirectory;
            layout.Controls.Add(dataLabel, 0, 8);

            Label footer = new Label();
            footer.AutoSize = true;
            footer.MaximumSize = new Size(820, 0);
            footer.Text = "程序不联网，不需要管理员权限，也不包含自动提交或云同步。";
            footer.ForeColor = SystemColors.GrayText;
            layout.Controls.Add(footer, 0, 9);

            page.Controls.Add(layout);
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            state = store.Load(out loadWarnings);
            string defaultLocation = state.LastOutputDirectory;
            if (string.IsNullOrEmpty(defaultLocation) || !Directory.Exists(defaultLocation))
            {
                defaultLocation = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            }
            if (string.IsNullOrEmpty(defaultLocation) || !Directory.Exists(defaultLocation))
            {
                defaultLocation = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            }
            if (string.IsNullOrEmpty(defaultLocation) || !Directory.Exists(defaultLocation))
            {
                defaultLocation = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }
            locationBox.Text = defaultLocation ?? "";
            lastAutoDate = DateTime.Today;
            autoNameCheckBox.Checked = true;
            ApplyDefaultEngineeringName();
            RefreshUi();
            if (loadWarnings != null && loadWarnings.Count > 0)
            {
                MessageBox.Show(string.Join("\n", loadWarnings.ToArray()), "状态读取提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RefreshUi()
        {
            if (state == null)
            {
                return;
            }
            TemplateDefinition template = state.ActiveTemplate;
            templateInfoLabel.Text = "当前模板：" + template.Name + "　当前启用 " + template.ActiveFolders.Count + " 个文件夹，另有 " + template.FutureFolders.Count + " 个未来扩展项（不创建）。";
            BuildPreviewTree(template);
            UpdateTargetPreview();
            syncDirectoryLabel.Text = string.IsNullOrEmpty(state.TemplateDirectory)
                ? "样板目录：未关联（不影响用程序模板创建工程）"
                : "样板目录：" + state.TemplateDirectory;
            evaluation = TemplateSyncService.Evaluate(state);
            syncStatusLabel.Text = "状态：" + evaluation.Summary;
            switch (evaluation.Kind)
            {
                case SyncKind.Consistent:
                case SyncKind.BothChangedSame:
                    syncStatusLabel.ForeColor = Color.DarkGreen;
                    break;
                case SyncKind.Conflict:
                case SyncKind.Inconsistent:
                case SyncKind.DirectoryUnavailable:
                case SyncKind.DirectoryUnreadable:
                    syncStatusLabel.ForeColor = Color.DarkRed;
                    break;
                default:
                    syncStatusLabel.ForeColor = Color.DarkOrange;
                    break;
            }
            List<string> details = new List<string>();
            details.AddRange(evaluation.Details);
            if (evaluation.Inspection != null && evaluation.Inspection.ExtraFiles.Count > 0)
            {
                details.Add("样板目录含未纳入模板的文件（不会复制到新工程，也不会被删除）：" + string.Join("、", evaluation.Inspection.ExtraFiles.ToArray()));
            }
            syncSummaryLabel.Text = details.Count > 0 ? string.Join("\n", details.ToArray()) : "";
            syncPreviewButton.Enabled = evaluation.Kind != SyncKind.Unlinked
                && evaluation.Kind != SyncKind.DirectoryUnavailable
                && evaluation.Kind != SyncKind.DirectoryUnreadable;
        }

        private void BuildPreviewTree(TemplateDefinition template)
        {
            previewTree.BeginUpdate();
            previewTree.Nodes.Clear();
            TreeNode root = new TreeNode(template.Name + "（新工程名）");
            previewTree.Nodes.Add(root);
            Dictionary<string, TreeNode> nodes = new Dictionary<string, TreeNode>(StringComparer.OrdinalIgnoreCase);
            nodes[""] = root;
            foreach (FolderSpec folder in template.ActiveFolders)
            {
                string[] segments = folder.Path.Split('/');
                string prefix = "";
                TreeNode parent = root;
                for (int i = 0; i < segments.Length; i++)
                {
                    string next = prefix.Length == 0 ? segments[i] : prefix + "/" + segments[i];
                    TreeNode node;
                    if (!nodes.TryGetValue(next, out node))
                    {
                        node = new TreeNode(segments[i] + "/");
                        parent.Nodes.Add(node);
                        nodes[next] = node;
                    }
                    parent = node;
                    prefix = next;
                }
            }
            root.Nodes.Add(new TreeNode(TemplateConstants.ReadmeFileName));
            previewTree.ExpandAll();
            previewTree.EndUpdate();
        }

        private void UpdateTargetPreview()
        {
            if (targetLabel == null)
            {
                return;
            }
            string parent = (locationBox.Text ?? "").Trim();
            string name = (engineeringNameBox.Text ?? "").Trim();
            if (name.Length == 0)
            {
                name = "（工程名称）";
            }
            if (parent.Length == 0)
            {
                targetLabel.Text = "将创建到：（请选择保存位置）";
                return;
            }
            try
            {
                targetLabel.Text = "将创建到：" + Path.Combine(parent, name);
            }
            catch
            {
                targetLabel.Text = "将创建到：" + parent + "\\" + name;
            }
        }

        private void ProjectTopicBox_TextChanged(object sender, EventArgs e)
        {
            if (autoNameCheckBox.Checked)
            {
                ApplyDefaultEngineeringName();
            }
            UpdateTargetPreview();
        }

        private void EngineeringNameBox_TextChanged(object sender, EventArgs e)
        {
            if (!updatingEngineeringName && autoNameCheckBox.Checked)
            {
                autoNameCheckBox.Checked = false;
            }
            UpdateTargetPreview();
        }

        private void AutoNameCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            if (!updatingEngineeringName && autoNameCheckBox.Checked)
            {
                ApplyDefaultEngineeringName();
            }
            UpdateTargetPreview();
        }

        private void RestoreDefaultNameButton_Click(object sender, EventArgs e)
        {
            if (!autoNameCheckBox.Checked)
            {
                autoNameCheckBox.Checked = true;
            }
            ApplyDefaultEngineeringName();
            UpdateTargetPreview();
        }

        private void ApplyDefaultEngineeringName()
        {
            if (engineeringNameBox == null || projectTopicBox == null)
            {
                return;
            }
            updatingEngineeringName = true;
            try
            {
                lastAutoDate = DateTime.Today;
                engineeringNameBox.Text = ProjectNameBuilder.BuildDefault(lastAutoDate, projectTopicBox.Text);
            }
            finally
            {
                updatingEngineeringName = false;
            }
        }

        private void BrowseButton_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择新工程的保存位置（将在其中创建以工程名命名的新文件夹）";
                dialog.ShowNewFolderButton = true;
                dialog.SelectedPath = Directory.Exists(locationBox.Text.Trim()) ? locationBox.Text.Trim() : "";
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    locationBox.Text = dialog.SelectedPath;
                }
            }
        }

        private void CreateButton_Click(object sender, EventArgs e)
        {
            ProjectCreationResult result = ProjectCreator.Create(state.ActiveTemplate, locationBox.Text, engineeringNameBox.Text, state.TemplateDirectory);
            if (!result.Success)
            {
                createStatusLabel.ForeColor = Color.DarkRed;
                createStatusLabel.Text = "创建失败：" + result.Error;
                MessageBox.Show(result.Error, "创建失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            lastCreatedPath = result.TargetRoot;
            openLastButton.Enabled = true;
            createStatusLabel.ForeColor = Color.DarkGreen;
            createStatusLabel.Text = "创建成功：" + result.TargetRoot;
            state.LastOutputDirectory = Path.GetDirectoryName(result.TargetRoot);
            try
            {
                store.Save(state);
            }
            catch (Exception ex)
            {
                MessageBox.Show("工程已创建，但保存上次保存位置失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            DialogResult open = MessageBox.Show("工程创建成功：\n" + result.TargetRoot + "\n\n是否打开工程文件夹？", "创建成功", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (open == DialogResult.Yes)
            {
                OpenFolder(result.TargetRoot);
            }
        }

        private void OpenLastButton_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(lastCreatedPath) && Directory.Exists(lastCreatedPath))
            {
                OpenFolder(lastCreatedPath);
            }
            else
            {
                MessageBox.Show("上次创建的工程文件夹已不存在。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void OpenFolder(string path)
        {
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\""));
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法打开文件夹：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void EditTemplateButton_Click(object sender, EventArgs e)
        {
            using (TemplateEditorForm editor = new TemplateEditorForm(state, store))
            {
                editor.TemplateSaved += delegate { RefreshUi(); };
                editor.ShowDialog(this);
            }
            RefreshUi();
        }

        private void ChooseDirectoryButton_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择样板目录（其中应包含带受管区块标记的说明.md）";
                dialog.ShowNewFolderButton = false;
                dialog.SelectedPath = Directory.Exists(state.TemplateDirectory) ? state.TemplateDirectory : "";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                string chosen = dialog.SelectedPath;
                string question = "将样板目录设为：\n" + chosen + "\n\n会以当前程序模板作为比较基线；之后任一侧的改动都需要预览并确认，不会自动写入。是否继续？";
                if (MessageBox.Show(question, "关联样板目录", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }
                state.TemplateDirectory = chosen;
                state.Baseline = state.ActiveTemplate.Clone();
                try
                {
                    store.Save(state);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("保存样板目录设置失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                RefreshUi();
            }
        }

        private void SyncPreviewButton_Click(object sender, EventArgs e)
        {
            RefreshUi();
            SyncAction action = SyncAction.None;
            using (SyncPreviewForm dialog = new SyncPreviewForm(state))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    action = dialog.SelectedAction;
                }
            }
            if (action == SyncAction.None)
            {
                return;
            }
            SyncEvaluation current = TemplateSyncService.Evaluate(state);
            switch (action)
            {
                case SyncAction.ApplyAppToDirectory:
                    ApplyAppToDirectory();
                    break;
                case SyncAction.ImportDirectoryToApp:
                    ImportDirectory(current);
                    break;
                case SyncAction.ImportDirectoryAsConflictResolution:
                    ImportDirectory(current);
                    break;
                case SyncAction.UpdateBaseline:
                    state.Baseline = state.ActiveTemplate.Clone();
                    SaveStateWithFeedback();
                    MessageBox.Show("同步基线已更新，两侧内容一致。", "同步完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    break;
                case SyncAction.ReconcileUsingDirectoryDraft:
                    TemplateDefinition draft = TemplateDirectoryInspector.BuildDirectoryAuthoritativeModel(current.Inspection);
                    if (draft == null)
                    {
                        MessageBox.Show("当前样板目录内容无法生成草稿，请先检查说明.md。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        break;
                    }
                    using (TemplateEditorForm editor = new TemplateEditorForm(state, store, draft))
                    {
                        editor.TemplateSaved += delegate { RefreshUi(); };
                        editor.ShowDialog(this);
                    }
                    break;
                case SyncAction.ReconcileUsingReadmeApply:
                    TemplateDefinition tableModel = current.Inspection.ParseResult.Template;
                    SyncApplyResult reconcile = TemplateSyncService.ApplyModelToDirectory(tableModel, state.TemplateDirectory, store);
                    if (!reconcile.Success)
                    {
                        MessageBox.Show("按说明表修正样板目录失败：\n" + reconcile.Error, "失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else
                    {
                        MessageBox.Show("样板目录已按说明表修正。\n" + string.Join("\n", reconcile.Applied.ToArray()) + (reconcile.BackupPath.Length > 0 ? "\n原说明已备份：" + reconcile.BackupPath : ""), "已完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    break;
            }
            RefreshUi();
        }

        private void ApplyAppToDirectory()
        {
            SyncApplyResult result = TemplateSyncService.ApplyModelToDirectory(state.ActiveTemplate, state.TemplateDirectory, store);
            if (!result.Success)
            {
                MessageBox.Show("应用失败，未更新同步基线：\n" + result.Error, "应用失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            state.Baseline = state.ActiveTemplate.Clone();
            SaveStateWithFeedback();
            MessageBox.Show("已将程序模板应用到样板目录。\n" + string.Join("\n", result.Applied.ToArray()) + (result.BackupPath.Length > 0 ? "\n原说明已备份：" + result.BackupPath : ""), "同步完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ImportDirectory(SyncEvaluation eval)
        {
            if (eval.Inspection == null || eval.Inspection.ParseResult == null || eval.Inspection.ParseResult.Template == null)
            {
                MessageBox.Show("没有可导入的有效样板说明。", "无法导入", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            TemplateDefinition incoming = eval.Inspection.ParseResult.Template.Clone();
            List<string> errors = TemplateValidator.Validate(incoming);
            if (errors.Count > 0)
            {
                MessageBox.Show("样板说明读出的模板无效：\n" + string.Join("\n", errors.ToArray()), "无法导入", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            state.ActiveTemplate = incoming;
            state.Baseline = incoming.Clone();
            if (!SaveStateWithFeedback())
            {
                return;
            }
            MessageBox.Show("已把样板目录的修改导入程序模板。", "导入完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private bool SaveStateWithFeedback()
        {
            try
            {
                store.Save(state);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("保存程序状态失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
    }
}
