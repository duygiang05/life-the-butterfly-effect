using System;
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace Life.Editor
{
    /// <summary>
    /// Automatically injects INTERNET, REQUEST_INSTALL_PACKAGES permissions and LifeInstallReceiver
    /// into the generated AndroidManifest.xml during Android Gradle build without overriding Unity's activity.
    /// </summary>
    public sealed class AndroidManifestPatcher : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder { get { return 100; } }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning("[LIFE.AndroidManifestPatcher] Manifest not found at " + manifestPath);
                return;
            }

            XmlDocument doc = new XmlDocument();
            doc.Load(manifestPath);

            const string androidNs = "http://schemas.android.com/apk/res/android";
            XmlNode manifestNode = doc.SelectSingleNode("/manifest");
            if (manifestNode == null) return;

            EnsurePermission(doc, manifestNode, androidNs, "android.permission.INTERNET");
            EnsurePermission(doc, manifestNode, androidNs, "android.permission.REQUEST_INSTALL_PACKAGES");

            XmlNode appNode = doc.SelectSingleNode("/manifest/application");
            if (appNode != null)
            {
                EnsureReceiver(doc, appNode, androidNs, "com.lifestudio.updater.LifeInstallReceiver");
            }

            doc.Save(manifestPath);
            Debug.Log("[LIFE.AndroidManifestPatcher] Patched AndroidManifest.xml with OTA updater permissions & receiver.");
        }

        private static void EnsurePermission(XmlDocument doc, XmlNode manifestNode, string androidNs, string permName)
        {
            XmlNodeList perms = manifestNode.SelectNodes("uses-permission");
            if (perms != null)
            {
                for (int i = 0; i < perms.Count; i++)
                {
                    XmlAttribute attr = perms[i].Attributes != null ? perms[i].Attributes["name", androidNs] : null;
                    if (attr != null && string.Equals(attr.Value, permName, StringComparison.Ordinal))
                    {
                        return;
                    }
                }
            }

            XmlElement elem = doc.CreateElement("uses-permission");
            elem.SetAttribute("name", androidNs, permName);
            manifestNode.PrependChild(elem);
        }

        private static void EnsureReceiver(XmlDocument doc, XmlNode appNode, string androidNs, string receiverClass)
        {
            XmlNodeList nodes = appNode.SelectNodes("receiver");
            if (nodes != null)
            {
                for (int i = 0; i < nodes.Count; i++)
                {
                    XmlAttribute attr = nodes[i].Attributes != null ? nodes[i].Attributes["name", androidNs] : null;
                    if (attr != null && string.Equals(attr.Value, receiverClass, StringComparison.Ordinal))
                    {
                        return;
                    }
                }
            }

            XmlElement rec = doc.CreateElement("receiver");
            rec.SetAttribute("name", androidNs, receiverClass);
            rec.SetAttribute("exported", androidNs, "false");
            appNode.AppendChild(rec);
        }
    }
}
