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
using System.Xml;
using System.Runtime.InteropServices;

namespace SG.MSBuild.Unity
{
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

        /// <summary>
        /// Returns a list of every Unity executable currently installed.
        /// </summary>
        /// <returns>
        /// And array of file paths to 'Unity.exe'. The array will be empty if nothing
        /// is found.
        /// </returns>
        /// <remarks>
        /// Does not currently support OSX
        /// </remarks>
        public static string[] FindExecutables(Action<string> log)
        {
            var installDirs = new List<string>();
            foreach(var programDir in SystemDirectory.GetProgramDirectories())
            {
                log(programDir);
                if(Environment.OSVersion.Platform == PlatformID.MacOSX ||
                   Environment.OSVersion.Platform == PlatformID.Unix)
                {
                    SearchOSX(programDir, installDirs);
                }
                else
                {
                    SearchWindows(programDir, installDirs);
                }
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

        private static void SearchOSX(string searchDir, List<string> installDirs)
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
        /// </param>
        /// <param name="path">
        /// Path to the unity executable if found (empty if not found).
        /// </param>
        /// <returns>
        /// The path to the Unity executable.
        /// </returns>
        /// <exception cref="InvalidVersionFormat">Thrown if the version string is not formatted correctly.</exception>
        public static bool TryFindVersion(string version, Action<string> log, out string path)
        {
            path = "";
            try
            {
                string[] values = version.Split('.');

                if (values.Length < 3)
                    throw new InvalidVersionFormat(version);

                string findPath;
                if(TryFindVersion(Convert.ToInt32(values[0]),
                                  Convert.ToInt32(values[1]),
                                  Convert.ToInt32(values[2]), log, out findPath))
                {
                    path = findPath;
                    log(string.Format("Path: {0}", path));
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
        public static bool GetVersionOsx(string filename, out int major, out int minor, out int build)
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

                    // Build may contain letters, we only want numeric values up to the letter if any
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

                    reader.Close();
                    return true;
                }
            }
            major = 0;
            minor = 0;
            build = 0;
            return false;
        }

        /// <summary>
        /// Finds the specific version of Unity that we request.
        /// </summary>
        /// <param name="major">Major version of executable.</param>
        /// <param name="minor">Minor Version of executable.</param>
        /// <param name="build">Build version of executable.</param>
        /// <param name="path">Path to the unity executable if found (empty if not found).</param>
        /// <returns>The path to the Unity executable.</returns>
        /// <exception cref="UnityVersionNotInstalled">Thrown if the specified Unity version is not installed.</exception>
        public static bool TryFindVersion(int major, int minor, int build, Action<string> log, out string path)
        {
            string[] exes = FindExecutables(log);
            path = "";
            for (int i = 0; i < exes.Length; i++)
            {
                log(string.Format("Exe: {0}", exes[i]));
                FileVersionInfo fileInfo = FileVersionInfo.GetVersionInfo(exes[i]);

                // Temporarily overriding version check on OSX
                if (Environment.OSVersion.Platform == PlatformID.MacOSX ||
                    Environment.OSVersion.Platform == PlatformID.Unix)
                {
                    int majorVer, minorVer, buildVer;
                    GetVersionOsx(exes[i], out majorVer, out minorVer, out buildVer);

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
                    if (fileInfo.FileMajorPart == major &&
                        fileInfo.FileMinorPart == minor &&
                        fileInfo.FileBuildPart == build)
                    {
                        path = exes[i];
                        log(string.Format("Found: {0}", exes[i]));
                        return true;
                    }
                }
            }

            log(string.Format("Nothing Found"));
            return false;
        }


        /// <summary>
        /// Returns the newest version of Unity installed on the system.
        /// </summary>
        /// <returns>The path to the Unity executable.</returns>
        /// <exception cref="UnityNotInstalled">Thrown if there does not appear to be any Unity versions installed.</exception> 
        public static string FindNewestVersion(Action<string> log)
        {
            string[] paths = FindExecutables(log);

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
        public UnityVersionNotInstalled(int major, int minor, int build)
            : base(string.Format("Could not find Unity v{0}.{1}.{2} installed on the system!", major, minor, build))
        {
            Major = major;
            Minor = minor;
            Build = build;
        }

        public UnityVersionNotInstalled(string requiredVersion)
            : base(string.Format("Could not find Unity v{0} installed on the system!", requiredVersion))
        {
        }

        public int Major { get; private set; }
        public int Minor { get; private set; }
        public int Build { get; private set; }
    }
}
