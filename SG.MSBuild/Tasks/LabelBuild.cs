//-----------------------------------------------------------------
//  Copyright © 2013-16 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   10/31/2013
//-----------------------------------------------------------------

using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;

using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    /// <summary>
    /// Label a mobile application (apk or ipa) with versioning information.
    /// 
    /// An app with the name 'Example.ipa' would be renamed to
    /// 'Example_v(Major)_(Minor)_r(Revision).ipa'.
    /// 
    /// This labeling will be applied to all apps in <see cref="SourceDir"/>.
    /// </summary>
    public class LabelBuild : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string Revision { get; set; }

        [Required]
        public string SourceDir { get; set; }

        public int Major { get; set; }

        public int Minor { get; set; }

        public bool IncludeDate { get; set; }

        public LabelBuild()
        {
            Major = -1;
            Minor = -1;
        }

        public override bool Execute()
        {
            string todayString = IncludeDate ? (Today + "_") : "";
            
            var versionParts = BuildVersion();
            string versionPart = string.Join("_", versionParts);

            // This keeps our revision readable if we don't use major/minor
            // Some Examples:
            // DATE_v1_0_r12345
            // r12345
            // DATE_r12345
            string vSeparator = versionParts.Count > 1 ? "v" : "";
            AddVersionInformationToOutputs("{0}{1}{2}",
                todayString, vSeparator, versionPart);

            return true;
        }

        private string Today
        {
            get { return DateTime.Now.ToString("yyyy-MM-dd"); }
        }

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
            result.Add(string.Format("r{0}", Revision));
            return result;
        }

        private void AddVersionInformationToOutputs(string label, params object[] args)
        {
            var dir = new DirectoryInfo(SourceDir);
            foreach (FileInfo f in dir.GetFiles().Where(CanLabel))
            {
                string newName = string.Format("{0}_{1}{2}",
                        f.Name.Replace(f.Extension, string.Empty),
                        string.Format(label, args),
                        f.Extension);

                if(f.DirectoryName != null)
                    newName = Path.Combine(f.DirectoryName, newName);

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
                // Has not been versioned previously (only version freshly built apps)
                
        }

        private const string LocalBuild = "localbuild";
    }
}
