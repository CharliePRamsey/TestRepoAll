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

namespace SG.MSBuild.Unreal
{
    /// <summary>
    /// Helper object for locating Unreal installations.
    /// </summary>
    public class UnrealAppLocator
    {
        private static string AppPath
        {
            get
            {
                PlatformID os = Environment.OSVersion.Platform;

                if (os == PlatformID.MacOSX || os == PlatformID.Unix)
                {
//                    return @"UE4Editor.app/Contents/MacOS/Unreal";
                    throw new Exception("OSX NOt Yet Supported"); 
                }

                return @"UE4Editor.exe";
            }
        }

        /// <summary>
        /// Returns a list of every Unreal executable currently installed.
        /// </summary>
        /// <returns>
        /// And array of file paths to 'UE4Editor.exe'. The array will be empty if nothing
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

        private static void SearchWindows(string searchDir, List<string> installDirs)
        {
            var dirs = Directory.GetDirectories(searchDir).ToList()
                                .Where(d => d.Contains("\\Epic Games"));
            
            foreach(var dir in dirs)
            {
                var matching = Directory.EnumerateFiles(dir, AppPath, SearchOption.AllDirectories);
                installDirs.AddRange(matching);
            }
        }

        private static void SearchOsx(string searchDir, List<string> installDirs)
        {
            foreach(string dir in Directory.GetDirectories(searchDir))
            {
                string searchPath = Path.Combine(dir, AppPath);

                // Determine if the directory is an Unreal installation.
                if (!File.Exists(searchPath))
                    continue;

                // Add the Unreal installation to the list.
                installDirs.Add(searchPath);
            }
        }


        /// <summary>
        /// Finds the specific version of Unreal that we request.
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
        /// application bundle. Typically, this version number is identical to the user facing number that Unreal publicly 
        /// publishes.
        /// </param>
        /// <param name="path">
        /// Path to the Unreal executable if found (empty if not found).
        /// </param>
        /// <returns>
        /// The path to the Unreal executable.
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
        /// Finds the specific version of Unreal that we request.
        /// </summary>
        /// <param name="major">Major version of executable.</param>
        /// <param name="minor">Minor Version of executable.</param>
        /// <param name="build">Build version of executable.</param>
        /// <param name="revisionOrPatch">
        /// Optional "Private Part" section of the version number. This can be used for searching for a specific patch version.
        /// Pass null if you do not care about matching a specific patch version.
        /// </param>
        /// <param name="path">Path to the Unreal executable if found (empty if not found).</param>
        /// <returns>The path to the Unreal executable.</returns>
        /// <exception cref="UnrealVersionNotInstalled">Thrown if the specified Unreal version is not installed.</exception>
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


        /// <summary>
        /// Returns the newest version of Unreal installed on the system.
        /// </summary>
        /// <returns>The path to the Unreal executable.</returns>
        /// <exception cref="UnrealNotInstalled">Thrown if there does not appear to be any Unreal versions installed.</exception> 
        public static string FindNewestVersion()
        {
            string[] paths = FindExecutables();

            if (paths == null || paths.Length == 0)
                throw new UnrealNotInstalled();

            List<ExecutableData> sortedList = new List<ExecutableData>();

            for (int i = 0; i < paths.Length; i++)
                sortedList.Add(new ExecutableData(paths[i]));

            sortedList.Sort();

            return sortedList[0].Path;
        }

        // Internal class used for sorting installed versions of Unreal by version number.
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
    /// Represents an exception that is thrown when no valid installation of Unreal exists. 
    /// </summary>
    public class UnrealNotInstalled : Exception
    {
        public UnrealNotInstalled()
            : base("Unreal Engine is not currently installed")
        {

        }
    }

    /// <summary>
    /// Represents an exception that is thrown when a specific version of Unreal is not currently installed.
    /// </summary>
    public class UnrealVersionNotInstalled : Exception
    {
        public UnrealVersionNotInstalled(string requiredVersion)
            : base(string.Format("Could not find Unreal Engine v{0} installed on the system!", requiredVersion))
        {
            Version = requiredVersion;
        }

        public string Version { get; private set; }
    }
}
