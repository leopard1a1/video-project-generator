using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace VideoProjectGenerator.Core
{
    [DataContract]
    public sealed class FolderSpec
    {
        [DataMember(Order = 1)]
        public string Path { get; set; }

        [DataMember(Order = 2)]
        public string Description { get; set; }

        public FolderSpec Clone()
        {
            FolderSpec copy = new FolderSpec();
            copy.Path = Path;
            copy.Description = Description;
            return copy;
        }
    }

    [DataContract]
    public sealed class FutureFolderSpec
    {
        [DataMember(Order = 1)]
        public string Name { get; set; }

        [DataMember(Order = 2)]
        public string Description { get; set; }

        [DataMember(Order = 3)]
        public string When { get; set; }

        public FutureFolderSpec Clone()
        {
            FutureFolderSpec copy = new FutureFolderSpec();
            copy.Name = Name;
            copy.Description = Description;
            copy.When = When;
            return copy;
        }
    }

    [DataContract]
    public sealed class TemplateDefinition
    {
        [DataMember(Order = 1)]
        public int SchemaVersion { get; set; }

        [DataMember(Order = 2)]
        public string Name { get; set; }

        [DataMember(Order = 3)]
        public string Title { get; set; }

        [DataMember(Order = 4)]
        public List<string> Intro { get; set; }

        [DataMember(Order = 5)]
        public List<FolderSpec> ActiveFolders { get; set; }

        [DataMember(Order = 6)]
        public string ReadmeDescription { get; set; }

        [DataMember(Order = 7)]
        public List<string> AdditionalNotes { get; set; }

        [DataMember(Order = 8)]
        public List<string> Conventions { get; set; }

        [DataMember(Order = 9)]
        public List<FutureFolderSpec> FutureFolders { get; set; }

        [DataMember(Order = 10)]
        public List<string> Maintenance { get; set; }

        [DataMember(Order = 11)]
        public string ManualBefore { get; set; }

        [DataMember(Order = 12)]
        public string ManualAfter { get; set; }

        public static TemplateDefinition CreateEmpty()
        {
            TemplateDefinition value = new TemplateDefinition();
            value.SchemaVersion = TemplateConstants.SchemaVersion;
            value.Name = "";
            value.Title = "";
            value.Intro = new List<string>();
            value.ActiveFolders = new List<FolderSpec>();
            value.ReadmeDescription = "";
            value.AdditionalNotes = new List<string>();
            value.Conventions = new List<string>();
            value.FutureFolders = new List<FutureFolderSpec>();
            value.Maintenance = new List<string>();
            value.ManualBefore = "";
            value.ManualAfter = "";
            return value;
        }

        public TemplateDefinition Clone()
        {
            TemplateDefinition copy = new TemplateDefinition();
            copy.SchemaVersion = SchemaVersion;
            copy.Name = Name;
            copy.Title = Title;
            copy.Intro = Intro == null ? null : new List<string>(Intro);
            copy.ReadmeDescription = ReadmeDescription;
            copy.AdditionalNotes = AdditionalNotes == null ? null : new List<string>(AdditionalNotes);
            copy.Conventions = Conventions == null ? null : new List<string>(Conventions);
            copy.Maintenance = Maintenance == null ? null : new List<string>(Maintenance);
            copy.ManualBefore = ManualBefore;
            copy.ManualAfter = ManualAfter;
            copy.ActiveFolders = new List<FolderSpec>();
            if (ActiveFolders != null)
            {
                foreach (FolderSpec folder in ActiveFolders)
                {
                    copy.ActiveFolders.Add(folder == null ? null : folder.Clone());
                }
            }
            copy.FutureFolders = new List<FutureFolderSpec>();
            if (FutureFolders != null)
            {
                foreach (FutureFolderSpec future in FutureFolders)
                {
                    copy.FutureFolders.Add(future == null ? null : future.Clone());
                }
            }
            return copy;
        }
    }

    public static class TemplateConstants
    {
        public const int SchemaVersion = 1;
        public const string ReadmeFileName = "说明.md";
        public const string BeginMarker = "<!-- video-project-generator:begin -->";
        public const string EndMarker = "<!-- video-project-generator:end -->";
        public const string RootSuffix = "/（新工程改为项目名）";
        public const string DefaultResourceName = "VideoProjectGenerator.DefaultTemplate.json";
    }

    public static class TemplateNormalizer
    {
        public static void Normalize(TemplateDefinition template)
        {
            if (template == null)
            {
                return;
            }
            template.SchemaVersion = template.SchemaVersion <= 0 ? TemplateConstants.SchemaVersion : template.SchemaVersion;
            template.Name = CleanSingleLine(template.Name);
            template.Title = CleanSingleLine(template.Title);
            template.ReadmeDescription = CleanSingleLine(template.ReadmeDescription);
            template.Intro = NormalizeStrings(template.Intro, true);
            template.AdditionalNotes = NormalizeStrings(template.AdditionalNotes, false);
            template.Conventions = NormalizeStrings(template.Conventions, false);
            template.Maintenance = NormalizeStrings(template.Maintenance, false);
            template.ManualBefore = (template.ManualBefore ?? "").Trim('\r', '\n');
            template.ManualAfter = (template.ManualAfter ?? "").Trim('\r', '\n');

            List<FolderSpec> folders = new List<FolderSpec>();
            if (template.ActiveFolders != null)
            {
                foreach (FolderSpec folder in template.ActiveFolders)
                {
                    if (folder == null)
                    {
                        continue;
                    }
                    folder.Path = NormalizeRelativePath(folder.Path);
                    folder.Description = CleanSingleLine(folder.Description);
                    folders.Add(folder);
                }
            }
            template.ActiveFolders = folders;

            List<FutureFolderSpec> futures = new List<FutureFolderSpec>();
            if (template.FutureFolders != null)
            {
                foreach (FutureFolderSpec future in template.FutureFolders)
                {
                    if (future == null)
                    {
                        continue;
                    }
                    future.Name = NormalizeRelativePath(future.Name);
                    future.Description = CleanSingleLine(future.Description);
                    future.When = CleanSingleLine(future.When);
                    futures.Add(future);
                }
            }
            template.FutureFolders = futures;
        }

        public static string NormalizeRelativePath(string path)
        {
            if (path == null)
            {
                return "";
            }
            string value = path.Trim().Replace('\\', '/');
            while (value.IndexOf("//", StringComparison.Ordinal) >= 0)
            {
                value = value.Replace("//", "/");
            }
            return value.Trim('/');
        }

        public static string CleanSingleLine(string value)
        {
            if (value == null)
            {
                return "";
            }
            string cleaned = value.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
            return cleaned.Trim();
        }

        private static List<string> NormalizeStrings(List<string> values, bool keepParagraphs)
        {
            List<string> result = new List<string>();
            if (values == null)
            {
                return result;
            }
            foreach (string raw in values)
            {
                if (raw == null)
                {
                    continue;
                }
                string value;
                if (keepParagraphs)
                {
                    value = raw.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
                }
                else
                {
                    value = CleanSingleLine(raw);
                }
                if (value.Length > 0)
                {
                    result.Add(value);
                }
            }
            return result;
        }
    }

    public static class JsonCodec
    {
        public static string Serialize<T>(T value, bool indented)
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
            using (MemoryStream stream = new MemoryStream())
            {
                serializer.WriteObject(stream, value);
                string json = Encoding.UTF8.GetString(stream.ToArray());
                if (!indented)
                {
                    return json;
                }
                return json;
            }
        }

        public static T Deserialize<T>(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException("json");
            }
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            using (MemoryStream stream = new MemoryStream(bytes))
            {
                object value = serializer.ReadObject(stream);
                return (T)value;
            }
        }

        public static TemplateDefinition CloneTemplate(TemplateDefinition template)
        {
            if (template == null)
            {
                return null;
            }
            string json = Serialize<TemplateDefinition>(template, false);
            TemplateDefinition copy = Deserialize<TemplateDefinition>(json);
            TemplateNormalizer.Normalize(copy);
            return copy;
        }
    }
}
