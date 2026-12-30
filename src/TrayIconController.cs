using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace VideoProjectGenerator
{
    internal sealed class TrayIconController : IDisposable
    {
        private readonly Form owner;
        private readonly NotifyIcon notifyIcon;
        private readonly ContextMenuStrip menu;
        private readonly ToolStripMenuItem showItem;
        private readonly ToolStripMenuItem hideItem;
        private readonly ToolStripMenuItem exitItem;
        private readonly Icon ownedIcon;
        private bool disposed;

        internal TrayIconController(Form owner, string toolTipText, Icon icon)
        {
            if (owner == null)
            {
                throw new ArgumentNullException("owner");
            }
            if (icon == null)
            {
                throw new ArgumentNullException("icon");
            }

            this.owner = owner;
            ownedIcon = icon;

            menu = new ContextMenuStrip();
            showItem = new ToolStripMenuItem("显示主窗口");
            hideItem = new ToolStripMenuItem("隐藏到托盘");
            exitItem = new ToolStripMenuItem("退出");

            showItem.Click += delegate { ShowOwnerWindow(); };
            hideItem.Click += delegate { HideOwnerWindow(); };
            exitItem.Click += delegate { ExitApplication(); };
            menu.Items.Add(showItem);
            menu.Items.Add(hideItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);
            menu.Opening += Menu_Opening;

            notifyIcon = new NotifyIcon();
            notifyIcon.Icon = ownedIcon;
            notifyIcon.Text = toolTipText;
            notifyIcon.ContextMenuStrip = menu;
            notifyIcon.MouseClick += NotifyIcon_MouseClick;
        }

        internal bool Visible
        {
            get { return !disposed && notifyIcon.Visible; }
        }

        internal bool CanHide
        {
            get { return !disposed && owner.Visible && owner.Enabled; }
        }

        internal bool CanExit
        {
            get { return !disposed && owner.Enabled && !owner.IsDisposed; }
        }

        internal NotifyIcon NotifyIcon
        {
            get { return notifyIcon; }
        }

        internal ContextMenuStrip Menu
        {
            get { return menu; }
        }

        internal void Show()
        {
            if (!disposed)
            {
                notifyIcon.Visible = true;
            }
        }

        internal void RefreshMenuState()
        {
            if (disposed)
            {
                return;
            }
            showItem.Enabled = true;
            hideItem.Enabled = CanHide;
            exitItem.Enabled = CanExit;
        }

        internal void ShowOwnerWindow()
        {
            if (disposed || owner.IsDisposed)
            {
                return;
            }

            Form target = owner;
            Form active = Form.ActiveForm;
            if (active != null && !ReferenceEquals(active, owner) && active.Visible && !active.IsDisposed)
            {
                target = active;
            }
            else if (!owner.Enabled)
            {
                target = FindOpenModalForm();
                if (target == null)
                {
                    return;
                }
            }

            if (ReferenceEquals(target, owner))
            {
                if (!owner.Visible)
                {
                    owner.Show();
                }
                if (owner.WindowState == FormWindowState.Minimized)
                {
                    owner.WindowState = FormWindowState.Normal;
                }
            }
            else if (!target.Visible)
            {
                target.Show();
            }

            target.Activate();
            target.BringToFront();
        }

        internal void HideOwnerWindow()
        {
            if (CanHide)
            {
                owner.Hide();
            }
        }

        internal void ExitApplication()
        {
            if (CanExit)
            {
                owner.Close();
            }
        }

        private Form FindOpenModalForm()
        {
            foreach (Form form in Application.OpenForms)
            {
                if (form.Visible && form.Modal && !form.IsDisposed)
                {
                    return form;
                }
            }
            return null;
        }

        private void Menu_Opening(object sender, CancelEventArgs e)
        {
            if (disposed)
            {
                e.Cancel = true;
                return;
            }
            RefreshMenuState();
        }

        private void NotifyIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (!disposed && e.Button == MouseButtons.Left)
            {
                ShowOwnerWindow();
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            try
            {
                notifyIcon.Visible = false;
                notifyIcon.MouseClick -= NotifyIcon_MouseClick;
                notifyIcon.Icon = null;
                notifyIcon.Dispose();
            }
            catch
            {
            }
            try
            {
                menu.Opening -= Menu_Opening;
                menu.Dispose();
            }
            catch
            {
            }
            try
            {
                ownedIcon.Dispose();
            }
            catch
            {
            }
        }
    }
}
