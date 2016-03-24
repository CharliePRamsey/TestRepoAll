// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: October 16 2015
// ------------------------------------------------------------------------------
//
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace SG.MSBuild
{
    /// <summary>
    /// Retrieves the most recent changelist for a workspace and provides
    /// it as a revision number for app versioning. This task assumes that 
    /// the workspace being queried has the project at the workspace root.
    /// </summary>
    public class PerforceRevisionProvider : IRevisionProvider
    {
        public PerforceRevisionProvider(PerforceInfo info)
        {
            if(!info.IsValid())
                throw new ArgumentException("All fields in PerforceInfo must be filled out", "info");

            _info = info;
            Errors = new List<string>();
        }
        
        /// <summary>
        /// Gets any errors that ocurred while retrieving the revision number.
        /// </summary>
        public IEnumerable<string> Errors
        {
            get; private set;
        }

        /// <summary>
        /// Gets the revision for a Perforce workspace
        /// </summary>
        /// <returns>Revision number</returns>
        public int GetRevision()
        {
            using(var p4 = new Process())
            {
                var errors = new List<string>();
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

                string message = "";
                p4.OutputDataReceived += (sender, e) =>
                {
                    if(!string.IsNullOrEmpty(e.Data))
                        message = e.Data;
                };

                p4.ErrorDataReceived += (sender, e) =>
                {
                    if(!string.IsNullOrEmpty(e.Data))
                    {
                        errors.Add(e.Data);
                    }
                };
                p4.WaitForExit();
                
                Errors = errors;
                return ParseVersion(message);
            }
        }

        private string GetP4Path()
        {
            string pathToP4 = _info.P4Path ?? "";
            return Path.Combine(pathToP4, "p4");
        }

        private int ParseVersion(string mostRecent)
        {
            if(string.IsNullOrEmpty(mostRecent))
                return 0;
                
            int result = 0;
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

            return result;
        }

        private string GetArguments()
        {
            return string.Format(
                "-c {0} -u {1} -p {2} changes -m1 //{3}/{4}/... #have",
                    _info.Workspace,
                    _info.Username,
                    _info.Host,
                    _info.Workspace,
                    _info.Project);
        }
        
        private readonly PerforceInfo _info;
    }
}