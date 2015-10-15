using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SG.MSBuild.Unity;

namespace SchellBuild
{
    class Program
    {
        static void Main(string[] args)
        {
            string path;
            UnityAppLocator.TryFindVersion("5.2.0", Console.WriteLine, out path);
        }
    }
}
