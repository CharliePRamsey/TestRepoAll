//-----------------------------------------------------------------
//  Copyright © 2013-16 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   10/31/2013
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    /// <summary>
    /// Label a mobile application (apk or ipa) with versioning information.
    /// 
    /// The task will attempt to smartly build the revision information
    /// to keep it as readable as possible. For example, Revisions that 
    /// include the word "local" are treated as a special case and will 
    /// leave off the "r" rev prefix.
    /// 
    /// Examples:
    // Some Examples:
    // App_DATE_v1_0_r12345
    // App_r12345
    // App_DATE_r12345
    // App_v1_1_localbuild
    /// 
    /// This labeling will be applied to all apps in <see cref="SourceDir"/>.
    /// </summary>
    public class LabelBuild : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string SourceDir { get; set; }

        public int Major { get; set; }

        public int Minor { get; set; }

        public string Revision { get; set; }

        public bool IncludeDate { get; set; }

        public string Descriptor { get; set; }

        [Output]
        public string Label { get; set; }

        public LabelBuild()
        {
            Major = -1;
            Minor = -1;
            Revision = "";
        }

        public override bool Execute()
        {
            var versionParts = BuildVersion();
            string versionPart = string.Join("_", versionParts);
            string todayString = GetDateString(versionPart);

            // This keeps our revision readable if we don't use major/minor
            string vSeparator = versionParts.Count > 1 ? "v" : "";
            AddVersionInformationToOutputs("{0}{1}{2}{3}",
                todayString, vSeparator, versionPart, Descriptor);

            return true;
        }

        private string GetDateString(string versionPart)
        {
            string result = "";
            if (IncludeDate)
            {
                result = Today;
                if (!string.IsNullOrEmpty(versionPart))
                {
                    result += "_";
                }
            }

            return result;
        }

        private string Today => DateTime.Now.ToString(TodaysDate.StandardFormat);

        private List<string> BuildVersion()
        {
            var result = new List<string>();
            if (Major >= 0)
            {
                result.Add(Major.ToString());
            }

            if (Minor >= 0)
            {
                result.Add(Minor.ToString());
            }

            if (!string.IsNullOrEmpty(Revision))
            {
                string rPrefix = Revision.ToLower().Contains("local") ? "" : "r";
                result.Add($"{rPrefix}{Revision}");
            }

            return result;
        }

        private void AddVersionInformationToOutputs(string label, params object[] args)
        {
            var dir = new DirectoryInfo(SourceDir);

            foreach (FileInfo f in dir.GetFiles().Where(CanLabel))
            {
                string versionString = string.Format(label, args);
                Log.LogMessage("here!", MessageImportance.High);

                string newName = string.Format("{0}{1}{2}{3}",
                        f.Name.Replace(f.Extension, string.Empty),
                        versionString.Length > 0 ? "_" : "",
                        versionString,
                        f.Extension);

                newName = newName.Replace(" ", "");

                if(f.DirectoryName != null)
                    newName = Path.Combine(f.DirectoryName, newName);

                Label = newName;
                Log.LogMessage(MessageImportance.High, "[Label] {0} -> {1}", f.Name, newName);
                if (!File.Exists(newName))
                {
                    File.Move(f.FullName, newName);
                }
                else
                {
                    Log.LogMessage("Already labeled: {0}", newName);
                }
            }
        }

        private bool CanLabel(FileInfo f)
        {
            return Platform.IsMobileExtension(f.Extension);
        }
    }
}
