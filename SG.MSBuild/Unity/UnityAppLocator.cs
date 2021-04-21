//-----------------------------------------------------------------
//  Copyright © 2012 Schell Games, LLC. All Rights Reserved. 
//
//  Author: William Roberts
//  Date:   04/15/2012
//-----------------------------------------------------------------

// ReSharper disable StringIndexOfIsCultureSpecific.1

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;

namespace SG.MSBuild.Unity
{
    public struct EngineVersion
    {
        public int Major { get; }
        public int Minor { get; }
        public int Build { get; }
        public string Patch { get; }

        public EngineVersion(Int32 major, Int32 minor, Int32 build, string patch)
        {
            Major = major;
            Minor = minor;
            Build = build;
            Patch = patch;
        }

        public bool EqualTo(FileVersionInfo fileInfo)
        {
            Console.WriteLine($"checking version: Maj {fileInfo.FileMajorPart} Min {fileInfo.FileMinorPart} Bui {fileInfo.FileBuildPart} Pat {fileInfo.FilePrivatePart}");
            if (string.IsNullOrWhiteSpace(Patch))
            {
                Console.WriteLine("No patch");
                if (fileInfo.FileMajorPart == Major &&
                    fileInfo.FileMinorPart == Minor &&
                    fileInfo.FileBuildPart == Build)
                {
                    return true;
                }
            }
            else
            {
                Console.WriteLine("Yes patch");
                if (fileInfo.FileMajorPart == Major &&
                    fileInfo.FileMinorPart == Minor &&
                    fileInfo.FileBuildPart == Build &&
                    fileInfo.FilePrivatePart == Convert.ToInt32(Patch))
                {
                    return true;
                }
            }

            return false;
        }

        public static EngineVersion FromString(string version)
        {
            Match values = Regex.Match(version, @"(\d*)\.(\d*)\.(\d*)\.?(.*)");
            if (!values.Success)
                throw new InvalidVersionFormat(version);

            // Index 0 will be the entire captured string, so start at 4 instead.
            var major = Convert.ToInt32(values.Groups[1].Value);
            var minor = Convert.ToInt32(values.Groups[2].Value);
            var build = Convert.ToInt32(values.Groups[3].Value);

            // The remainder of the version string. 
            // This will either be a source control revision number (on Windows) 
            // or a letter followed by a patch number (OSX)
            var patch = values.Groups[4].Value;

            var result = new EngineVersion(major, minor, build, patch);
            Console.WriteLine("Parsed: " + result);
            return result;
        }

        public override string ToString()
        {
            string p = string.IsNullOrEmpty(Patch) ? "" : " " + Patch;
            return $"Version: {Major}.{Minor}.{Build}{p}";
        }
    }

    /// <summary>
    /// Helper object for locating Unity installations.
    /// </summary>
    public class UnityAppLocator
    {
        private static string UnityPath
        {
            get
            {
                PlatformID os = Environment.OSVersion.Platform;

                if (os == PlatformID.MacOSX || os == PlatformID.Unix)
                {
                    return @"Unity.app/Contents/MacOS/Unity";
                }

                return @"Unity.exe";
            }
        }

        public static string DefaultHubPath
        {
            get
            {
                PlatformID os = Environment.OSVersion.Platform;

                if (os == PlatformID.MacOSX || os == PlatformID.Unix)
                {
                    return @"Unity.app/Contents/MacOS/Unity";
                }

                return @"C:\Program Files\Unity\Hub\Editor";
            }
        }

        /// <summary>
        /// Returns a list of every Unity executable currently installed.
        /// </summary>
        /// <returns>
        /// And array of file paths to 'Unity.exe'. The array will be empty if nothing
        /// is found.
        /// </returns>
        public static string[] FindExecutables()
        {
            var installDirs = new List<string>();
            foreach(var programDir in SystemDirectory.GetProgramDirectories())
            {
                if(Platform.IsApple())
                {
                    SearchOsx(programDir, installDirs);
                }
                else
                {
                    SearchWindows(programDir, installDirs);
                }
            }

            return installDirs.ToArray();
        }

        /// <summary>
        /// Returns a list of every Unity executable currently installed.
        /// </summary>
        /// <returns>
        /// And array of file paths to 'Unity.exe'. The array will be empty if nothing
        /// is found.
        /// </returns>
        public static string[] FindExecutables(string inDirectory)
        {
            var installDirs = new List<string>();
            if(Platform.IsApple())
            {
                SearchOsx(inDirectory, installDirs);
            }
            else
            {
                SearchWindows(inDirectory, installDirs);
            }

            return installDirs.ToArray();
        }

        private static void SearchWindows(string searchDir, List<string> installDirs)
        {
            var dirs = Directory.GetDirectories(searchDir).ToList()
                                .Where(d => d.Contains("\\Unity"));
            
            foreach(var dir in dirs)
            {
                var matching = Directory.EnumerateFiles(dir, UnityPath, SearchOption.AllDirectories);
                installDirs.AddRange(matching);
            }
        }

        private static void SearchOsx(string searchDir, List<string> installDirs)
        {
            foreach(string dir in Directory.GetDirectories(searchDir))
            {
                string searchPath = Path.Combine(dir, UnityPath);

                // Determine if the directory is an Unity installation.
                if (!File.Exists(searchPath))
                    continue;

                // Add the Unity installation to the list.
                installDirs.Add(searchPath);
            }
        }


        /// <summary>
        /// Finds the specific version of Unity that we request.
        /// </summary>
        /// <param name="version">
        /// String should be in the form {major}.{minor}.{build} where each numeric value is a unsigned integer.
        /// 
        /// Note that there is optional support for finding a specific patch version. However, this functionallity is not 
        /// consitent between OSX and Windows.
        /// 
        /// + On Windows, the executable has a version number of the form X.X.X.XXXXX. The 4th  number appears to be
        /// an source control revision number. To find the number, right click the exe, choose "Propertie"s and then click 
        /// the Details tab. The full version number will be listed as "File Version". 
        /// + On OSX, The version number is a string embedded within the plist.info file that is contained within the
        /// application bundle. Typically, this version number is identical to the user facing number that Unity publicly 
        /// publishes.
        /// </param>
        /// <param name="path">
        /// Path to the unity executable if found (empty if not found).
        /// </param>
        /// <returns>
        /// The path to the Unity executable.
        /// </returns>
        /// <exception cref="InvalidVersionFormat">Thrown if the version string is not formatted correctly.</exception>
        public static bool TryFindVersion(string version, out string path)
        {
            path = "";
            try
            {
                Match values = Regex.Match(version, @"(\d*)\.(\d*)\.(\d*)\.?(.*)");

                if (!values.Success)
                    throw new InvalidVersionFormat(version);

                string findPath;
                if(TryFindVersion(
                                  // Index 0 will be the entire captured string, so start at 4 instead.
                                  Convert.ToInt32(values.Groups[1].Value), 
                                  Convert.ToInt32(values.Groups[2].Value),
                                  Convert.ToInt32(values.Groups[3].Value),
                                   // The remainder of the version string. 
                                   // This will either be a source control revision number (on Windows) 
                                   // or a letter followed by a patch number (OSX)
                                  values.Groups[4].Value,                  
                                  out findPath))
                {
                    path = findPath;
                    return true;
                }
                
                return false;
            }
            catch (FormatException)
            {
                path = "";
                return false;
            }
        }

        /// <summary>
        /// Gets the version information for an app on OSX
        /// </summary>
        /// <param name="filename">Filename of the app to get version info for</param>
        /// <param name="major">Major version of executable</param>
        /// <param name="minor">Minor version of executable</param>
        /// <param name="build">Build version of executable</param>
        /// <param name="revisionOrPatch">Optional patch or revision number of the executable.</param>
        public static bool GetVersionOsx(string filename, out int major, out int minor, out int build, out string revisionOrPatch)
        {
            int idx = filename.LastIndexOf('/');
            string plistfile = filename.Substring(0, idx) + "/../Info.plist";

            using(var reader = new XmlTextReader(plistfile))
            while (reader.ReadToFollowing("dict"))
            while (reader.ReadToFollowing("key"))
            {
                string content = reader.ReadElementContentAsString();
                if (content == "CFBundleVersion")
                {
                    string version = reader.ReadElementString();

                    // Parse the version string
                    
                    string strMajor = version.Substring(0, version.IndexOf("."));
                    string strRest = version.Substring(version.IndexOf(".") + 1);

                    string strMinor = strRest.Substring(0, strRest.IndexOf("."));
                    string strBuild = strRest.Substring(strRest.IndexOf(".") + 1);

                    // Build may contain letters, we only want numeric values up to the letter if any character.
                    string strBuildNum = "";

                    int i;
                    for (i = 0; i < strBuild.Length; i++)
                    {
                        if (!(strBuild[i] >= '0' && strBuild[i] <= '9'))
                            break;

                        strBuildNum += strBuild[i];
                    }

                    major = Convert.ToInt32(strMajor);
                    minor = Convert.ToInt32(strMinor);
                    build = Convert.ToInt32(strBuildNum);
                    
                    // Determine if there is a patch (p{num}) or revision (f{num}) tag located after the build number.
                    if (i < strBuild.Length - 1)
                        revisionOrPatch = strBuild.Substring(i, strBuild.Length - 1);
                    else
                        revisionOrPatch = string.Empty;

                    reader.Close();
                    return true;
                }
            }
            major = 0;
            minor = 0;
            build = 0;
            revisionOrPatch = string.Empty;
            return false;
        }

        /// <summary>
        /// Finds the specific version of Unity that we request.
        /// </summary>
        /// <param name="major">Major version of executable.</param>
        /// <param name="minor">Minor Version of executable.</param>
        /// <param name="build">Build version of executable.</param>
        /// <param name="revisionOrPatch">
        /// Optional "Private Part" section of the version number. This can be used for searching for a specific patch version.
        /// Pass null if you do not care about matching a specific patch version.
        /// </param>
        /// <param name="path">Path to the unity executable if found (empty if not found).</param>
        /// <returns>The path to the Unity executable.</returns>
        /// <exception cref="UnityVersionNotInstalled">Thrown if the specified Unity version is not installed.</exception>
        public static bool TryFindVersion(int major, int minor, int build, string revisionOrPatch, out string path)
        {
            string[] exes = FindExecutables();
            path = "";
            for (int i = 0; i < exes.Length; i++)
            {
                FileVersionInfo fileInfo = FileVersionInfo.GetVersionInfo(exes[i]);

                // Temporarily overriding version check on OSX
                if (Platform.IsApple())
                {
                    int majorVer, minorVer, buildVer;
                    string revOrPatchVer;
                    GetVersionOsx(exes[i], out majorVer, out minorVer, out buildVer, out revOrPatchVer);

                    // If no revision or patch was specified, just compare the first three numbers.
                    if (string.IsNullOrWhiteSpace(revisionOrPatch))
                    {
                        if (majorVer == major &&
                            minorVer == minor &&
                            buildVer == build)
                        {
                            path = exes[i];
                            return true;
                        }
                    }
                    else
                    {
                        if (majorVer == major &&
                            minorVer == minor &&
                            buildVer == build &&
                            !string.IsNullOrWhiteSpace(revOrPatchVer) &&
                            string.Equals(revisionOrPatch, revOrPatchVer, StringComparison.OrdinalIgnoreCase))
                        {
                            path = exes[i];
                            return true;
                        }
                    }
                }
                else
                {
                    // If no revision or patch was specified, just compare the first three numbers.
                    if (string.IsNullOrWhiteSpace(revisionOrPatch))
                    {
                        if (fileInfo.FileMajorPart == major &&
                            fileInfo.FileMinorPart == minor &&
                            fileInfo.FileBuildPart == build)
                        {
                            path = exes[i];
                            return true;
                        }
                    }
                    else
                    {
                        if (fileInfo.FileMajorPart == major &&
                            fileInfo.FileMinorPart == minor &&
                            fileInfo.FileBuildPart == build &&
                            fileInfo.FilePrivatePart == Convert.ToInt32(revisionOrPatch))
                        {
                            path = exes[i];
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public static bool TrySearchUnityHub(string versionString, out string path, string hubPath="")
        {
            if (Platform.IsApple())
            {
                throw new NotImplementedException("Apple hub searches are not currently supported");
            }

            string hubToSearch = !string.IsNullOrEmpty(hubPath) ? hubPath : DefaultHubPath;
            foreach (DirectoryInfo engineDir in new DirectoryInfo(hubToSearch).EnumerateDirectories())
            {
                if (engineDir.Name == versionString)
                {
                    DirectoryInfo editorDir = new DirectoryInfo(Path.Combine(engineDir.FullName, "Editor"));
                    foreach (FileInfo file in editorDir.EnumerateFiles("Unity.exe"))
                    {
                        path = file.FullName;
                        return true;
                        
                    }
                }
            }

            path = "";
            return false;
        }


        /// <summary>
        /// Returns the newest version of Unity installed on the system.
        /// </summary>
        /// <returns>The path to the Unity executable.</returns>
        /// <exception cref="UnityNotInstalled">Thrown if there does not appear to be any Unity versions installed.</exception> 
        public static string FindNewestVersion()
        {
            string[] paths = FindExecutables();

            if (paths == null || paths.Length == 0)
                throw new UnityNotInstalled();

            List<ExecutableData> sortedList = new List<ExecutableData>();

            for (int i = 0; i < paths.Length; i++)
                sortedList.Add(new ExecutableData(paths[i]));

            sortedList.Sort();

            return sortedList[0].Path;
        }

        // Internal class used for sorting installed versions of Unity by version number.
        private class ExecutableData : IComparable<ExecutableData>
        {
            public ExecutableData(string path)
            {
                Path = path;
                _version = FileVersionInfo.GetVersionInfo(path);
            }

            public string Path { get; private set; }

            public int CompareTo(ExecutableData other)
            {
                if (_version.FileMajorPart > other._version.FileMajorPart ||
                    _version.FileMajorPart < other._version.FileMajorPart ||
                    _version.FileMinorPart > other._version.FileMinorPart ||
                    _version.FileMinorPart < other._version.FileMinorPart ||
                    _version.FileBuildPart > other._version.FileBuildPart ||
                    _version.FileBuildPart < other._version.FileBuildPart ||
                    _version.FilePrivatePart > other._version.FilePrivatePart ||
                    _version.FilePrivatePart < other._version.FilePrivatePart)
                {
                    return -1;
                }

                return 0;
            }

            private readonly FileVersionInfo _version;
        }
    }

    /// <summary>
    /// Represents an invald version format string.
    /// </summary>
    public class InvalidVersionFormat : Exception
    {
        private const string FormatedMessage = "Version must be in the format of '{{major}}.{{minor}}.{{build}}', was provided '{0}'!";

        public InvalidVersionFormat(string version)
            : base(string.Format(FormatedMessage, version))
        {

        }

        public InvalidVersionFormat(string version, Exception ex)
            : base(string.Format(FormatedMessage, version), ex)
        {

        }
    }

    /// <summary>
    /// Represents an exception that is thrown when no valid installation of Unity exists. 
    /// </summary>
    public class UnityNotInstalled : Exception
    {
        public UnityNotInstalled()
            : base("Unity is not currently installed")
        {

        }
    }

    /// <summary>
    /// Represents an exception that is thrown when a specific version of Unity is not currently installed.
    /// </summary>
    public class UnityVersionNotInstalled : Exception
    {
        public UnityVersionNotInstalled(string requiredVersion)
            : base(string.Format("Could not find Unity v{0} installed on the system!", requiredVersion))
        {
            Version = requiredVersion;
        }

        public string Version { get; private set; }
    }
}
