//-----------------------------------------------------------------
//  Copyright © 2013 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   10/31/2013
//-----------------------------------------------------------------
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
        public int Major { get; set; }

        [Required]
        public int Minor { get; set; }

        [Required]
        public string Revision { get; set; }

        [Required]
        public string SourceDir { get; set; }

        public override bool Execute()
        {
            string label = string.Format("v{0}_{1}_r{2}", Major, Minor, Revision);            
            AddVersionInformationToOutputs(label);
            return true;
        }

        private void AddVersionInformationToOutputs(string label)
        {
            var dir = new DirectoryInfo(SourceDir);
            foreach (FileInfo f in dir.GetFiles())
            {
                if (IsMobileExtension(f.Extension) && 
                    !f.Name.Contains("_v") &&
                    f.DirectoryName != null)
                {
                    string newName = string.Format("{0}_{1}{2}",
                        f.Name.Replace(f.Extension, string.Empty),
                        label, 
                        f.Extension);

                    Log.LogMessage("[Label] {0} -> {1}", f.Name, newName);
                    newName = Path.Combine(f.DirectoryName, newName);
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
        }

        private bool IsMobileExtension(string ext)
        {
            return (ext == ".apk" || ext == ".ipa");
        }
    }
}
