using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SG.MSBuild;
using System.Diagnostics;
using System.IO;


namespace SchellBuild
{
    class Program
    {
        static void Main(string[] args)
        {
            string networkPath = "\\\\polarity\\Projects\\SchellBuild\\NetworkCopyTest.txt";

            Console.WriteLine("Network File Exists={0}", File.Exists(networkPath));

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string localPath = Path.Combine(desktop, "LocalCopy.txt");
            if (File.Exists(localPath))
                File.Delete(localPath);

            File.Copy(networkPath, localPath);
        }
    }
}
