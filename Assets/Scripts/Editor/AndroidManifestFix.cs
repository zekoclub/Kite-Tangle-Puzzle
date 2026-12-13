using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

// Turns on Android Auto Backup for the game's saves (PlayerPrefs = shared prefs): Android backs them up to the
// player's Google Drive about once a day and restores them on reinstall or a new phone. No sign-in needed.
// Cheat guard: saves (coins, hints, progress) must not come out through `adb backup`.
//  - Android 12+: adb backup skips apps that target 31+, and data_extraction_rules covers cloud + device transfer.
//  - Android 9-11: backup_rules only includes the prefs when the backup is client-side encrypted (cloud, not adb).
//  - Android 7-8: requireFlags is ignored there, so adb backup could still read them (small, old share).
// tools:replace wins over any library that sets these. Runs on every Android build.
public class AndroidManifestFix : IPostGenerateGradleAndroidProject
{
    const string AndroidNs = "http://schemas.android.com/apk/res/android";
    const string ToolsNs = "http://schemas.android.com/tools";

    const string BackupRules =
@"<?xml version=""1.0"" encoding=""utf-8""?>
<full-backup-content>
    <include domain=""sharedpref"" path=""."" requireFlags=""clientSideEncryption"" />
</full-backup-content>
";

    const string ExtractionRules =
@"<?xml version=""1.0"" encoding=""utf-8""?>
<data-extraction-rules>
    <cloud-backup>
        <include domain=""sharedpref"" path=""."" />
    </cloud-backup>
    <device-transfer>
        <include domain=""sharedpref"" path=""."" />
    </device-transfer>
</data-extraction-rules>
";

    public int callbackOrder => 0;

    // `path` is the unityLibrary module; the app's own manifest is in the launcher module next to it.
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        foreach (var module in new[] { path, Path.Combine(path, "..", "launcher") })
        {
            string main = Path.Combine(module, "src", "main");
            string manifest = Path.Combine(main, "AndroidManifest.xml");
            if (!File.Exists(manifest)) continue;
            string xmlDir = Path.Combine(main, "res", "xml");
            Directory.CreateDirectory(xmlDir);
            File.WriteAllText(Path.Combine(xmlDir, "kt_backup_rules.xml"), BackupRules);
            File.WriteAllText(Path.Combine(xmlDir, "kt_data_extraction_rules.xml"), ExtractionRules);
            Patch(manifest);
        }
    }

    static void Patch(string file)
    {
        var doc = new XmlDocument();
        doc.Load(file);
        var root = doc.DocumentElement;
        if (root == null) return;
        if (!root.HasAttribute("xmlns:tools")) root.SetAttribute("xmlns:tools", ToolsNs);

        if (root.SelectSingleNode("application") is not XmlElement app)
        {
            app = doc.CreateElement("application");
            root.AppendChild(app);
        }
        Set(doc, app, "android", "allowBackup", AndroidNs, "true");
        Set(doc, app, "android", "fullBackupContent", AndroidNs, "@xml/kt_backup_rules");
        Set(doc, app, "android", "dataExtractionRules", AndroidNs, "@xml/kt_data_extraction_rules");
        string replace = app.GetAttribute("replace", ToolsNs);
        foreach (var a in new[] { "android:allowBackup", "android:fullBackupContent", "android:dataExtractionRules" })
            if (!replace.Contains(a)) replace = string.IsNullOrEmpty(replace) ? a : replace + "," + a;
        Set(doc, app, "tools", "replace", ToolsNs, replace);
        doc.Save(file);
        Debug.Log("[AndroidManifestFix] Auto Backup on (prefs only) in " + file);
    }

    // Explicit prefixes, so the file says android:/tools: instead of generated ones.
    static void Set(XmlDocument doc, XmlElement element, string prefix, string name, string ns, string value)
    {
        var attr = element.GetAttributeNode(name, ns) ?? doc.CreateAttribute(prefix, name, ns);
        attr.Value = value;
        element.SetAttributeNode(attr);
    }
}
