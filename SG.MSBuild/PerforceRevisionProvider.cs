// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: October 16 2015
// ------------------------------------------------------------------------------
//
using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;

namespace SG.MSBuild
{
    public class PerforceRevisionProvider : IRevisionProvider
    {
        public PerforceRevisionProvider(PerforceInfo info)
        {
            if(!info.IsValid())
                throw new ArgumentException("All fields in PerforceInfo must be filled out", "info");            
            
            Info = info;
        }

        public PerforceInfo Info { get; set; }

        public int GetRevision()
        {
            using(var p4 = new Process())
            {
                
                p4.StartInfo = new ProcessStartInfo
                    {
                        FileName = "p4",
                        Arguments = GetArguments(),
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false
                    };

                p4.Start();
                p4.BeginOutputReadLine();
                p4.BeginErrorReadLine();

                var messages = new List<string>();
                p4.OutputDataReceived += (object sender, DataReceivedEventArgs e) =>
                    {
                        if(!string.IsNullOrEmpty(e.Data))
                            messages.Add(e.Data);
                    };

                p4.ErrorDataReceived += (object sender, DataReceivedEventArgs e) =>
                    {
                        if(!string.IsNullOrEmpty(e.Data))
                            Console.WriteLine(e.Data);
                    };
                p4.WaitForExit();

                return ParseVersion(messages);
            }
        }

        private int ParseVersion(IEnumerable<string> messages)
        {
            int result = 0;
            string mostRecent = messages.FirstOrDefault();
            if (mostRecent != null)
            {
                string[] parts = mostRecent.Split(' ');
                if (parts.Length >= 2)
                {
                    if(!int.TryParse(parts[1], out result))
                    {
                        string err = string.Format("Could not parse revision '{0}' from '{1}'",
                                         parts[1], mostRecent);
                        throw new Exception(err);
                    }
                }
            }

            return result;
        }

        private string GetArguments()
        {
            return string.Format(
                "-c {0} -u {1} -p {2} changes -m1 //{3}/{4}/... \\#have",
                    Info.Workspace,
                    Info.Username,
                    Info.Host,
                    Info.Workspace,
                    Info.Project);
        }
    }
}