using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor.PackageManager;
using UnityEngine;

namespace Adverty5.Editor
{
    internal static class SDKLocator
    {
        internal static string AdvertyDirectory
        {
            get {
                return string.IsNullOrEmpty(advertyAssetDirectory) ? advertyPackageDirectory : advertyAssetDirectory;
            }
        }

        internal static string AdvertyAssetPath
        {
            get {
                return string.IsNullOrEmpty(advertyAssetPath) ? advertyPackageAssetPath : advertyAssetPath;
            }
        }

        internal static string SamplesAssetPath
        {
            get {
                return advertySamplesPath;
            }
        }

        private static string advertyPackageDirectory;
        private static string advertyAssetDirectory;
        private static string advertyPackageAssetPath;
        private static string advertyAssetPath;
        private static PackageInfo packageInfo;
        private static string advertySamplesPath;
        private const string VERSION_MATCH_PATTERN = @"(\d+\.\d+\.\d+).*";
        private const int VERSION_MATCH_GROUP_INDEX = 0;

        static SDKLocator()
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            packageInfo = PackageInfo.FindForAssembly(assembly);

            if (packageInfo != null)
            {
                advertyPackageDirectory = packageInfo.resolvedPath;
                advertyPackageAssetPath = packageInfo.assetPath;
            }
            else
            {
                DirectoryInfo[] directories = new DirectoryInfo(Application.dataPath).GetDirectories("Adverty5");
                if (directories.Length > 0)
                {
                    advertyAssetDirectory = directories[0].FullName.Replace("\\", "/");
                }

                int assetsFolderIndex = advertyAssetDirectory.IndexOf("Assets");
                if (assetsFolderIndex >= 0)
                {
                    advertyAssetPath = advertyAssetDirectory.Substring(assetsFolderIndex);
                }
            }

            advertySamplesPath = GetSamplesPath();
        }

        private static string GetSamplesPath()
        {
            if (packageInfo == null)
            {
                return AdvertyAssetPath;
            }

            DirectoryInfo projectDirectoryInfo = new DirectoryInfo(Application.dataPath);

            foreach (DirectoryInfo directory in projectDirectoryInfo.GetDirectories("Example",
                                                                                    SearchOption.AllDirectories))
            {
                DirectoryInfo parent = directory.Parent;
                Match match = Regex.Match(parent.Name, VERSION_MATCH_PATTERN);
                bool IsParentFolderNameAPackageVersion =
                    match.Success && match.Groups[VERSION_MATCH_GROUP_INDEX].Success;
                if (IsParentFolderNameAPackageVersion && parent.Parent.Name == packageInfo.displayName)
                {
                    string folderPath = directory.FullName.Replace("\\", "/");
                    return folderPath.Substring(folderPath.IndexOf("Assets"));
                }
            }

            return AdvertyAssetPath;
        }
    }
}
