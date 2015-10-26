using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using SG.MSBuild;
using System.Diagnostics;


namespace SchellBuild
{
    class Program
    {
        static void Main(string[] args)
        {
            if(args.Length < 1)
            {
                Console.WriteLine("Must specify a workspace as the first argument.");
                return;
            }

            string workspace = args[0];
            var perforceInfo = new PerforceInfo
            {
                Workspace = workspace,
                Username = "epolicaro",
                Host = "192.168.7.41:1666",
                Project = "Breathe"
            };

            var version = new PerforceRevisionProvider(perforceInfo);
            Console.WriteLine(version.GetRevision());
        }
    }
}
