using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace VideoProjectGenerator.Core
{
    public static class DefaultTemplate
    {
        public static TemplateDefinition Load()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            string resourceName = null;
            foreach (string name in assembly.GetManifestResourceNames())
            {
                if (name == TemplateConstants.DefaultResourceName || name.EndsWith("DefaultTemplate.json", StringComparison.Ordinal))
                {
                    resourceName = name;
                    break;
                }
            }
            if (resourceName == null)
            {
                throw new InvalidOperationException("内置模板资源不存在。");
            }
            using (Stream stream = assembly.GetManifestResourceStream(resourceName))
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
            {
                string json = reader.ReadToEnd();
                TemplateDefinition template = JsonCodec.Deserialize<TemplateDefinition>(json);
                TemplateNormalizer.Normalize(template);
                List<string> errors = TemplateValidator.Validate(template);
                if (errors.Count > 0)
                {
                    throw new InvalidOperationException("内置模板无效：" + string.Join("；", errors.ToArray()));
                }
                return template;
            }
        }
    }
}
