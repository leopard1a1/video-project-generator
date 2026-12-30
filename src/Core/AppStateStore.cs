using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Text;

namespace VideoProjectGenerator.Core
{
    [DataContract]
    public sealed class AppState
    {
        [DataMember(Order = 1)]
        public int SchemaVersion { get; set; }

        [DataMember(Order = 2)]
        public TemplateDefinition ActiveTemplate { get; set; }

        [DataMember(Order = 3)]
        public string TemplateDirectory { get; set; }

        [DataMember(Order = 4)]
        public TemplateDefinition Baseline { get; set; }

        [DataMember(Order = 5)]
        public string LastOutputDirectory { get; set; }
    }

    public sealed class AppStateStore
    {
        public string DataDirectory { get; private set; }
        public string StatePath { get; private set; }
        public string BackupDirectory { get; private set; }

        public AppStateStore(string dataDirectory)
        {
            if (string.IsNullOrEmpty(dataDirectory))
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(local))
                {
                    local = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                }
                dataDirectory = Path.Combine(local, "VideoProjectGenerator");
            }
            DataDirectory = Path.GetFullPath(dataDirectory);
            StatePath = Path.Combine(DataDirectory, "state.json");
            BackupDirectory = Path.Combine(DataDirectory, "backups");
        }

        public AppState Load(out List<string> warnings)
        {
            warnings = new List<string>();
            AppState state = CreateDefault();
            if (!File.Exists(StatePath))
            {
                return state;
            }
            try
            {
                string json = File.ReadAllText(StatePath, Encoding.UTF8);
                AppState loaded = JsonCodec.Deserialize<AppState>(json);
                if (loaded == null)
                {
                    throw new InvalidDataException("状态文件内容为空。");
                }
                if (loaded.SchemaVersion > TemplateConstants.SchemaVersion)
                {
                    throw new InvalidDataException("状态文件版本比当前程序支持的更新。");
                }
                if (loaded.ActiveTemplate == null)
                {
                    throw new InvalidDataException("状态文件缺少活动模板。");
                }
                TemplateNormalizer.Normalize(loaded.ActiveTemplate);
                if (loaded.Baseline != null)
                {
                    TemplateNormalizer.Normalize(loaded.Baseline);
                }
                if (loaded.Baseline == null)
                {
                    loaded.Baseline = loaded.ActiveTemplate.Clone();
                }
                loaded.SchemaVersion = TemplateConstants.SchemaVersion;
                loaded.TemplateDirectory = loaded.TemplateDirectory ?? "";
                loaded.LastOutputDirectory = loaded.LastOutputDirectory ?? "";
                return loaded;
            }
            catch (Exception ex)
            {
                warnings.Add("读取程序状态失败，原文件保持不变：" + StatePath + "；" + ex.Message + "。本次使用内置模板启动。");
                return state;
            }
        }

        public static AppState CreateDefault()
        {
            AppState state = new AppState();
            state.SchemaVersion = TemplateConstants.SchemaVersion;
            state.ActiveTemplate = DefaultTemplate.Load();
            state.TemplateDirectory = "";
            state.Baseline = state.ActiveTemplate.Clone();
            state.LastOutputDirectory = "";
            return state;
        }

        public void Save(AppState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException("state");
            }
            if (state.ActiveTemplate == null)
            {
                throw new InvalidOperationException("活动模板为空，不能保存状态。");
            }
            List<string> errors = TemplateValidator.Validate(state.ActiveTemplate);
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("活动模板无效：" + string.Join("；", errors.ToArray()));
            }
            Directory.CreateDirectory(DataDirectory);
            Directory.CreateDirectory(BackupDirectory);
            if (File.Exists(StatePath))
            {
                BackupExistingState();
            }
            state.SchemaVersion = TemplateConstants.SchemaVersion;
            if (state.Baseline == null)
            {
                state.Baseline = state.ActiveTemplate.Clone();
            }
            string json = JsonCodec.Serialize<AppState>(state, true);
            WriteAtomically(StatePath, json);
        }

        private void BackupExistingState()
        {
            Directory.CreateDirectory(BackupDirectory);
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            string target = Path.Combine(BackupDirectory, "state-" + stamp + ".json");
            File.Copy(StatePath, target, true);
        }

        public string BackupReadme(string readmePath)
        {
            if (string.IsNullOrEmpty(readmePath) || !File.Exists(readmePath))
            {
                return "";
            }
            Directory.CreateDirectory(BackupDirectory);
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            string target = Path.Combine(BackupDirectory, "readme-" + stamp + ".md");
            File.Copy(readmePath, target, true);
            return target;
        }

        public static void WriteAtomically(string path, string content)
        {
            string directory = Path.GetDirectoryName(path);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, content, new UTF8Encoding(false));
                const uint MoveFileReplaceExisting = 0x1;
                const uint MoveFileWriteThrough = 0x8;
                if (!MoveFileEx(temp, path, MoveFileReplaceExisting | MoveFileWriteThrough))
                {
                    throw new IOException("无法替换文件：" + new Win32Exception(Marshal.GetLastWin32Error()).Message);
                }
            }
            finally
            {
                if (File.Exists(temp))
                {
                    try
                    {
                        File.Delete(temp);
                    }
                    catch
                    {
                    }
                }
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool MoveFileEx(string existingFileName, string newFileName, uint flags);
    }
}
