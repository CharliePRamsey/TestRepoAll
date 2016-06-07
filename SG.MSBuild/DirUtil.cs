// ----------------------------------------------------------------------------
//  Copyright © 2016 Schell Games, LLC. All Rights Reserved. 
// 
//  Author: Eric Policaro
// 
//  Date: 06/07/2016
// ----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;

namespace SG.MSBuild
{
    public static class DirUtil
    {
        /// <summary>
        /// Remove the <see cref="FileAttributes.ReadOnly"/> from 
        /// all files in the specified directory.
        /// </summary>
        /// <param name="dir">Target directory</param>
        /// <param name="recursive">
        /// If set to <c>true</c>, continue the operation recursively
        /// </param>
        public static void ClearReadonlyFlags(DirectoryInfo dir, bool recursive=true)
        {
            if (dir == null || !dir.Exists)
                return;

            foreach (FileInfo file in dir.GetFiles())
            {
                var attributes = File.GetAttributes(file.FullName);
                if ((attributes & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                {
                    File.SetAttributes(file.FullName, attributes & ~FileAttributes.ReadOnly);
                }
            }

            if (recursive)
            {
                foreach (DirectoryInfo subDir in dir.EnumerateDirectories())
                {
                    ClearReadonlyFlags(subDir);
                }    
            }
        }
    }
}