using System.IO;
using System.Linq;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;

namespace Sheeko.EditorTools
{
    /// <summary>
    /// Keeps the promise that a child's nickname and progress stay on the device: no cloud backup, no copy to a new phone,
    /// and no internet permission.
    /// </summary>
    public sealed class AndroidPrivacy : IPostGenerateGradleAndroidProject
    {
        const string Android = "http://schemas.android.com/apk/res/android";

        static readonly string[] Places = { "root", "file", "database", "sharedpref", "external" };

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var file = Path.Combine(path, "src/main/AndroidManifest.xml");
            var doc = new XmlDocument();
            doc.Load(file);
            var application = (XmlElement)doc.SelectSingleNode("/manifest/application");
            application.SetAttribute("allowBackup", Android, "false");
            application.SetAttribute("fullBackupContent", Android, "false");
            // from Android 12 on, copying to a new phone has its own rules
            application.SetAttribute("dataExtractionRules", Android, "@xml/sheeko_data_rules");
            // Unity asks for the internet in every build. Only a development build needs it, for the profiler
            if (!EditorUserBuildSettings.development)
                foreach (var p in doc.SelectNodes("/manifest/uses-permission").Cast<XmlElement>().Where(p => p.GetAttribute("name", Android) == "android.permission.INTERNET").ToArray())
                    p.ParentNode.RemoveChild(p);
            doc.Save(file);

            var folder = Path.Combine(path, "src/main/res/xml");
            Directory.CreateDirectory(folder);
            var nothing = string.Concat(Places.Select(p => "    <exclude domain=\"" + p + "\" path=\".\" />\n"));
            File.WriteAllText(Path.Combine(folder, "sheeko_data_rules.xml"),
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<data-extraction-rules>\n  <cloud-backup>\n" + nothing + "  </cloud-backup>\n  <device-transfer>\n" + nothing + "  </device-transfer>\n</data-extraction-rules>\n");
        }
    }
}
