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
using System.IO;
using System.Linq;

namespace SG.MSBuild
{
    /// <summary>
    /// Retrieves the most recent changelist for a workspace and provides
    /// it as a revision number for app versioning. This task assumes that 
    /// the workspace being queried has the project at it's workspace root.
    /// 
    /// The path checked when querying the workspace is:
    /// //{{Workspace}}/{Project}
    ///
    /// {{Workspace}} and {{Project}} are defined by the <see cref="PerforceInfo"/> provided
    /// in <see cref="PerforceRevisionProvider(PerforceInfo)"/> or <see cref="PerforceRevisionProvider.Info"/>
    /// </summary>
    /// 
    /// If the p4 command line tool is not available from the system path,
    /// the path can be provided (<see cref="P4Path"/>).
    public class PerforceRevisionProvider : IRevisionProvider
    {
        public PerforceRevisionProvider(PerforceInfo info)
        {
            if(!info.IsValid())
                throw new ArgumentException("All fields in PerforceInfo must be filled out", "info");

            P4Path = "";

            Info = info;
        }

        /// <summary>
        /// Gets or sets the info instance used to open the Perforce connection.
        /// </summary>
        public PerforceInfo Info { get; set; }

        /// <summary>
        /// Gets or sets the the path to the perforce command line executable.
        /// If this isn't set, it is assumed it is mapped to the system PATH (or equivalent).
        /// </summary>
        public string P4Path { get; set; }

        /// <summary>
        /// Gets the revision for a Perforce workspace
        /// </summary>
        /// <returns>Revision number</returns>
        public int GetRevision()
        {
            using(var p4 = new Process())
            {
                p4.StartInfo = new ProcessStartInfo
                {
                    FileName = GetP4Path(),
                    Arguments = GetArguments(),
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false
                };

                p4.Start();
                p4.BeginOutputReadLine();
                p4.BeginErrorReadLine();

                var messages = new List<string>();
                p4.OutputDataReceived += (sender, e) =>
                {
                    if(!string.IsNullOrEmpty(e.Data))
                        messages.Add(e.Data);
                };

                p4.ErrorDataReceived += (sender, e) =>
                {
                    if(!string.IsNullOrEmpty(e.Data))
                        Console.WriteLine(e.Data);
                };
                p4.WaitForExit();

                return ParseVersion(messages);
            }
        }

        private string GetP4Path()
        {
            string pathToP4 = P4Path ?? "";
            return Path.Combine(pathToP4, "p4");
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