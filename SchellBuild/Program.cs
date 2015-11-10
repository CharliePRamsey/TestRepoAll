using System;
using System.Diagnostics;
using System.IO;

namespace SchellBuild
{
    class Program
    {
        static int Main(string[] args)
        {
            string networkPath = GetNetworkPath();
            if (VerifyConnection(networkPath))
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string localPath = "SG.MSBuild.dll";
                if (File.Exists(localPath))
                    File.Delete(localPath);

                File.Copy(networkPath, localPath);
                Console.WriteLine(GetBuildVersion(localPath));
                return 0;
            }
            else
            {
                return 1;
            }
        }

        static string GetNetworkPath()
        {
            if (IsApple())
            {
                return "/Volumes/Projects/SchellBuild/SG.MSBuild.dll";
            }
            else
            {
                return @"\\polarity\Projects\SchellBuild\SG.MSBuild.dll";
            }
        }

        static bool VerifyConnection(string path)
        {
            if (File.Exists(path))
            {
                return true;
            }

            string msg = "Could not connect to polarity, verify your network connection.";
            if (IsApple())
            {
                msg = "Could not connect to polarity, ensure the drive is mounted at /Volumes/Projects.";
            }

            Console.WriteLine(msg);
            return false;
        }

        static bool IsApple()
        {
            return Environment.OSVersion.Platform == PlatformID.MacOSX ||
                   Environment.OSVersion.Platform == PlatformID.Unix;
        }

        /// <summary>
        /// Gets the version of SchellBuild currently in use.
        /// </summary>
        /// <returns>Assembly version</returns>
        /// <param name="path">Path to the assembly</param>
        static Version GetBuildVersion(string path)
        {
            var versionString = FileVersionInfo.GetVersionInfo(path).ProductVersion;
            return new Version(versionString);
        }
    }
}