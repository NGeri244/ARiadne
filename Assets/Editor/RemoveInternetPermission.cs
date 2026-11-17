using System.IO;
using System.Xml;
using UnityEditor.Android;

// Navigation works offline, but Unity adds the INTERNET permission whenever a package references networking code.
class RemoveInternetPermission : IPostGenerateGradleAndroidProject
{
    const string AndroidNamespace = "http://schemas.android.com/apk/res/android";
    const string InternetPermission = "android.permission.INTERNET";

    public int callbackOrder => 100;

    public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
    {
        string manifestPath = Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml");
        var manifest = new XmlDocument();
        manifest.Load(manifestPath);

        XmlNodeList permissions = manifest.SelectNodes("/manifest/uses-permission");
        for (int i = permissions.Count - 1; i >= 0; i--)
        {
            var permission = (XmlElement)permissions[i];
            if (permission.GetAttribute("name", AndroidNamespace) == InternetPermission)
                permission.ParentNode.RemoveChild(permission);
        }

        manifest.Save(manifestPath);
    }
}
