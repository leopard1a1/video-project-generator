using System;
using System.Threading;
using System.Windows.Forms;

namespace VideoProjectGenerator
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                MessageBox.Show("发生未处理的错误：" + e.Exception.Message, "视频工程创建器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show("程序无法启动：" + ex.Message, "视频工程创建器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
