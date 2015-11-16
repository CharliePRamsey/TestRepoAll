//-----------------------------------------------------------------
//  Copyright © 2012 Schell Games, LLC. All Rights Reserved. 
//
//  Author: William Roberts
//  Date:   03/08/2011
//-----------------------------------------------------------------

using System.Collections.Generic;
using System.IO;

namespace SG.MSBuild.Unity
{
    public class UnityProject
    {
        private const int MinScore = 5;
        private static readonly List<string> SearchList;

        static UnityProject()
        {
            string[] files = 
            {
                "assetDatabase3",
                "AssetImportState",
                "AssetServerCacheV3",
                "guidmapper",
                "expandedItems",
                "ScriptMapper",
                "MonoManager.asset",
                "AudioManager.asset",
                "BuildSettings.asset",
                "DynamicsManager.asset",
                "EditorBuildSettings.asset",
                "EditorSettings.asset",
                "InputManager.asset",
                "NetworkManager.asset",
                "ProjectSettings.asset",
                "QualitySettings.asset",
                "TagManager.asset",
                "TimeManager.asset"
            };

            SearchList = new List<string>();

            // Build a binary list of common file names that typically
            // reside within the projects library folder.
            for (int i = 0; i < files.Length; i++)
            {
                string lowercase = files[i].ToLower();
                int position = SearchList.BinarySearch(lowercase);

                if (position < 0)
                    SearchList.Insert(~position, lowercase);
            }
        }

        /// <summary>
        /// Determines if the specified directory is an Unity project.
        /// </summary>
        /// <param name="directory">The directory to test.</param>
        /// <returns>True if the specified directory is an Unity project.</returns>
        public static bool IsProject(string directory)
        {
            int score = 0;
            string[] files;
            string assetDir = Path.Combine(directory, "Assets");
            string libDir = Path.Combine(directory, "Library");
            string settingsDir = Path.Combine(directory, "ProjectSettings");

            if (!Directory.Exists(assetDir))
                return false;

            if (Directory.Exists(libDir))
            {
                files = Directory.GetFiles(libDir);

                // Lets try to identify a few common files in the Library folder.
                // Assume that this is indeed a Unity project if we verify the folder
                // has more then a certain number of typical Unity files.
                for (int i = 0; i < files.Length; i++)
                {
                    string fileName = Path.GetFileName(files[i]);
                    if (fileName != null)
                    {
                        fileName = fileName.ToLower();

                        // Search for the file in the list.
                        if (SearchList.BinarySearch(fileName) >= 0)
                            score++;

                        // Each time we identify a potential Unity3D project file, we 
                        // increase the score. Once we hit a certain threshold (MinScore)
                        // we declare the directory as being a Unity3D project.
                        if (score >= MinScore)
                            return true;    
                    }
                }
            }

            // If we made it this far, we may be using Unity 3.5.Let's check to see
            // if the new ProjectSettings directory exists.
            if (Directory.Exists(settingsDir))
            {
                files = Directory.GetFiles(settingsDir);

                // Lets try to identify a few common files in the ProjectSettings folder.
                for (int i = 0; i < files.Length; i++)
                {
                    string fileName = Path.GetFileName(files[i]);
                    if (fileName != null)
                    {
                        fileName = fileName.ToLower();

                        // Search for the file in the list.
                        if (SearchList.BinarySearch(fileName) >= 0)
                            score++;

                        if (score >= MinScore)
                            return true;
                    }
                }
            }

            return false;
        }
    }
}
