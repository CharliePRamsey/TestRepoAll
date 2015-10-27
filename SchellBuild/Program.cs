using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SG.MSBuild;
using System.Diagnostics;
using System.IO;
using System.Reflection;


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
                string localPath = Path.Combine(desktop, "SG.MSBuild.dll");
                if (File.Exists(localPath))
                    File.Delete(localPath);

                File.Copy(networkPath, localPath);
                Console.WriteLine(Platform.GetBuildVersion(localPath));
                return 0;
            }
            else
            {
                return 1;
            }
        }

        static string GetNetworkPath()
        {
            if (Platform.IsApple())
            {
                return string.Format("/Volumes/Projects/SchellBuild/SG.MSBuild.dll");
            }
            else
            {
                return string.Format(@"\\polarity\Projects\SchellBuild\SG.MSBuild.dll");
            }
        }

        static bool VerifyConnection(string path)
        {
            if (File.Exists(path))
            {
                return true;
            }

            if (Platform.IsApple())
            {
                Console.WriteLine("Could not connect to polarity, ensure the drive is mounted at /Volumes/Projects.");
            }
            else
            {
                Console.WriteLine("Could not connect to polarity, verify your network connection.");
            }

            return false;
        }
    }
}