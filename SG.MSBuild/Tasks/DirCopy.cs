// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: 12/17/2015 11:57:46 AM
// ------------------------------------------------------------------------------

using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    public class DirCopy : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string DestinationFolder { get; set; }

        [Required]
        public string SourceFolder { get; set; }

        public bool Recursive { get; set; }

        public bool RemoveDestination { get; set; }

        public override bool Execute()
        {
            if (!InputIsValid())
                return false;

            if (Directory.Exists(DestinationFolder) && RemoveDestination)
            {
                Log.LogMessage("[DirCopy] Removing destination folder: {0}", DestinationFolder);

                // Files under perforce control will be copied with their readonly
                // flags set, which will prevent us from cleaning up the directory.
                DirUtil.ClearReadonlyFlags(new DirectoryInfo(DestinationFolder));
                Directory.Delete(DestinationFolder, true);
            }

            Directory.CreateDirectory(DestinationFolder);

            string recursive = Recursive ? "(Recursive)" : "";
            Log.LogMessage(MessageImportance.High, 
                "[DirCopy] Copying folder {0}: {1}", recursive, SourceFolder);

            return CopyAll(new DirectoryInfo(SourceFolder), new DirectoryInfo(DestinationFolder));
        }

        private bool InputIsValid()
        {
            if (!Directory.Exists(SourceFolder))
            {
                Log.LogError("Folder does not exist: {0}", SourceFolder);
                return false;
            }

            if (!Directory.GetFiles(SourceFolder).Any())
            {
                Log.LogError("[DirCopy] Directory Is Empty: {0}", SourceFolder);
                return false;
            }

            return true;
        }

        private bool CopyAll(DirectoryInfo source, DirectoryInfo dest)
        {
            Directory.CreateDirectory(dest.FullName);

            foreach (FileInfo file in source.GetFiles())
            {
                string destFile = Path.Combine(dest.FullName, file.Name);
                Log.LogMessage("Copy: {0} -> {1}", file.FullName, destFile);
                file.CopyTo(destFile, true);
            }

            if (Recursive)
            {
                foreach (DirectoryInfo sourceSubDir in source.EnumerateDirectories())
                {
                    DirectoryInfo destSubdir = dest.CreateSubdirectory(sourceSubDir.Name);
                    CopyAll(sourceSubDir, destSubdir);
                }    
            }

            return true;
        }
    }
}
