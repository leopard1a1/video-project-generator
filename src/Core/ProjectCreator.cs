using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace VideoProjectGenerator.Core
{
    public sealed class ProjectCreationResult
    {
        public bool Success { get; set; }
        public string TargetRoot { get; set; }
        public string Error { get; set; }
        public List<string> CreatedPaths { get; set; }

        public ProjectCreationResult()
        {
            CreatedPaths = new List<string>();
        }
    }

    public static class ProjectCreator
    {
        public static ProjectCreationResult Create(TemplateDefinition template, string parentDirectory, string projectName, string linkedTemplateDirectory)
        {
            ProjectCreationResult result = new ProjectCreationResult();
            List<string> validation = TemplateValidator.Validate(template);
            if (validation.Count > 0)
            {
                result.Error = "模板无效：" + string.Join("；", validation.ToArray());
                return result;
            }
            string name = (projectName ?? "").Trim();
            string nameError;
            if (!PathRules.IsValidProjectName(name, out nameError))
            {
                result.Error = nameError;
                return result;
            }
            string parent;
            try
            {
                parent = Path.GetFullPath((parentDirectory ?? "").Trim());
            }
            catch (Exception ex)
            {
                result.Error = "保存位置路径无效：" + ex.Message;
                return result;
            }
            if (parent.Length == 0 || !Directory.Exists(parent))
            {
                result.Error = "保存位置不存在或不是文件夹：" + parent;
                return result;
            }
            if (!string.IsNullOrEmpty(linkedTemplateDirectory))
            {
                string templatePath;
                try
                {
                    templatePath = Path.GetFullPath(linkedTemplateDirectory.Trim());
                }
                catch
                {
                    templatePath = null;
                }
                if (templatePath != null && IsSameOrInside(parent, templatePath))
                {
                    result.Error = "保存位置不能是样板目录或其子目录，以免把工程写进样板。";
                    return result;
                }
            }

            string target = Path.Combine(parent, name);
            if (Directory.Exists(target) || File.Exists(target))
            {
                result.Error = "目标已存在，程序不会覆盖或合并：" + target;
                return result;
            }
            string deepest = Path.Combine(target, TemplateConstants.ReadmeFileName);
            foreach (FolderSpec folder in template.ActiveFolders)
            {
                string candidate = Path.Combine(target, folder.Path.Replace('/', Path.DirectorySeparatorChar));
                if (candidate.Length > deepest.Length)
                {
                    deepest = candidate;
                }
            }
            if (deepest.Length > 240)
            {
                result.Error = "生成路径过长，请缩短工程名称或选择更靠近盘符根目录的保存位置。";
                return result;
            }

            bool createdRoot = false;
            try
            {
                Directory.CreateDirectory(target);
                createdRoot = true;
                result.CreatedPaths.Add(target);
                foreach (FolderSpec folder in template.ActiveFolders)
                {
                    string path = Path.Combine(target, folder.Path.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(path);
                    result.CreatedPaths.Add(path);
                }
                string readmePath = Path.Combine(target, TemplateConstants.ReadmeFileName);
                string content = MarkdownTemplateCodec.Render(template);
                File.WriteAllText(readmePath, content, new UTF8Encoding(false));
                result.CreatedPaths.Add(readmePath);
                result.TargetRoot = target;
                result.Success = true;
                return result;
            }
            catch (Exception ex)
            {
                string rollbackNote = "";
                if (createdRoot)
                {
                    try
                    {
                        if (Directory.Exists(target))
                        {
                            Directory.Delete(target, true);
                        }
                    }
                    catch (Exception rollbackError)
                    {
                        rollbackNote = "；回滚失败：" + rollbackError.Message;
                    }
                }
                result.Error = "创建失败：" + ex.Message + rollbackNote;
                result.TargetRoot = target;
                return result;
            }
        }

        private static bool IsSameOrInside(string candidate, string root)
        {
            string c = Path.GetFullPath(candidate).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string r = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (c.Length == 0 || r.Length == 0)
            {
                return false;
            }
            if (string.Equals(c, r, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return c.StartsWith(r + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
    }
}
