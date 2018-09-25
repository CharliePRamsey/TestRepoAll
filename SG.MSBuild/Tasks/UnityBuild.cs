//-----------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved. 
//
//  Author: Eric S. Policaro
//  Date:   10/8/2015
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.Remoting.Messaging;
using System.Timers;
using antfx;
using Microsoft.Build.Framework;
using SG.MSBuild.Unity;

namespace SG.MSBuild.Tasks
{
    /// <summary>
    /// Custom MSBuild task for building a Unity player.
    /// </summary>
    public class UnityBuild : Microsoft.Build.Utilities.Task
    {
        /// <summary>
        /// If no log file is set, windows needs to set one in order to monitor
        /// log changes and send it to the console. This is the filename to use
        /// when forcing it to log to a file. 
        /// </summary>
        private const string DEFAULT_WINDOWS_LOG_FILE = "buildLog.txt";
        
        [Required]
        public string RequiredVersion { get; set; }

        [Required]
        public string UnityProjectPath { get; set; }

        [Required]
        public string Platform { get; set; }

        [Required]
        public string Method { get; set; }

        public string OutputDirectory { get; set; }

        public string Args { get; set; }

        public string Config { get; set; }

        public bool FindVersionStrict { get; set; }

        public string UnityOverride { get; set; }

        public string ScriptingBackend { get; set; }

        public bool RemoveNoGraphicsFlag { get; set; }
        
        private string logFile;

        public override bool Execute()
        {
            if (!UnityProject.IsProject(UnityProjectPath))
            {
                Log.LogError("[UnityBuild] '{0}' path is not a Unity project", UnityProjectPath);
                return false;
            }

            using (var unityProcess = new Process())
            {
                unityProcess.StartInfo = new ProcessStartInfo
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    FileName = GetUnityPath(),
                    Arguments = GetArgs()
                };

                try
                {
                    unityProcess.OutputDataReceived += (sender, args) =>
                    {
                        if (!string.IsNullOrEmpty(args.Data))
                            Log.LogMessage(MessageImportance.High, "{0}", args.Data);
                    };
                    unityProcess.ErrorDataReceived += (sender, args) =>
                    {
                        if (!string.IsNullOrEmpty(args.Data))
                            Log.LogWarning(args.Data);
                    };

                    if (Environment.OSVersion.Platform != PlatformID.MacOSX &&
                        Environment.OSVersion.Platform != PlatformID.Unix)
                    {
                        var projectInfo = new FileInfo(UnityProjectPath);
                        string log = Path.Combine(projectInfo.FullName, logFile);
                        Log.LogMessage(MessageImportance.Normal, "[UnityBuild] Will monitor log at " + log);

                        if (!File.Exists(log))
                        {
                            File.WriteAllText(logFile, "");
                        }
                        var monitor = new LogFileMonitor(log);
                        monitor.OnLine += (s, e) =>
                        {
                            Log.LogMessage(MessageImportance.Normal, e.Line.Trim());
                        };

                        monitor.Start();
                    }

                    Log.LogMessage(MessageImportance.High, "[UnityBuild] Build the Unity player... " + unityProcess.StartInfo.Arguments);
                    unityProcess.Start();
                    unityProcess.BeginOutputReadLine();
                    unityProcess.BeginErrorReadLine();
                    unityProcess.WaitForExit();
                    
                    Log.LogMessage(MessageImportance.High, "[UnityBuild] Unity execution completed.");

                    return (unityProcess.ExitCode == 0);
                }
                catch (Exception ex)
                {
                    Log.LogError("Exception while building, check the logs");
                    Log.LogError(ex.Message);
                    Log.LogError(ex.StackTrace);
                    return false;
                }
            }
        }
        
        /// <summary>
        /// Split the command line arguments into one string per argument set,
        /// taking quotes into account.
        /// </summary>
        /// <param name="commandLine">Argument string</param>
        /// <returns>List of arguments.</returns>
        private static string[] SplitArguments(string commandLine)
        {
            var parmChars = commandLine.ToCharArray();
            var inSingleQuote = false;
            var inDoubleQuote = false;
            for (var index = 0; index < parmChars.Length; index++)
            {
                if (parmChars[index] == '"' && !inSingleQuote)
                {
                    inDoubleQuote = !inDoubleQuote;
                    parmChars[index] = '\n';
                }
                if (parmChars[index] == '\'' && !inDoubleQuote)
                {
                    inSingleQuote = !inSingleQuote;
                    parmChars[index] = '\n';
                }
                if (!inSingleQuote && !inDoubleQuote && parmChars[index] == ' ')
                    parmChars[index] = '\n';
            }
            return (new string(parmChars)).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        }
        
        private string GetArgs()
        {
            string[] args = SplitArguments(Args);
            Dictionary<string, string> flags = new Dictionary<string, string>();

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith("-"))
                {
                    string flag = args[i].TrimStart('-');
                    string value = string.Empty;
                    int nextValue = i + 1;

                    if ((nextValue < args.Length) && !args[nextValue].StartsWith("-"))
                    {
                        value = args[nextValue];
                        i = nextValue;
                    }

                    flags[flag.ToLower()] = value;
                }
            }

            string logAddition = "";
            
            if (Environment.OSVersion.Platform != PlatformID.MacOSX &&
                Environment.OSVersion.Platform != PlatformID.Unix)
            {
                logFile = DEFAULT_WINDOWS_LOG_FILE;
                bool logFileSpecified = false;
                if (flags.ContainsKey("-logFile"))
                {
                    string logFileValue = flags["-logFile"];
                    if (!string.IsNullOrEmpty(logFileValue))
                    {
                        logFileSpecified = true;
                        logFile = logFileValue;
                    }
                }
                
                if (!logFileSpecified)
                    logAddition = "-logFile " + logFile;
            }

            var projectInfo = new FileInfo(UnityProjectPath);
            Log.LogMessage("Getting Args");
            string outputArg = !string.IsNullOrEmpty(OutputDirectory)
                ? "-outputDir " + OutputDirectory : "";

            string scriptingArg = string.Format("-{0}",
                string.IsNullOrEmpty(ScriptingBackend) ? "mono" : ScriptingBackend.ToLower());
            
            return string.Format(
                @"-projectPath  ""{0}"" -executeMethod {1} -quit -batchmode {7} -buildTarget {2} {3} {4} {5} {6} {8}",
                projectInfo.FullName,
                Method,
                Platform.ToLower(),
                IsConfigDebug() ? "-debug" : string.Empty,
                outputArg,
                scriptingArg,
                Args,
                RemoveNoGraphicsFlag ? "" : "-nographics",
                logAddition
            );
        }

        private bool IsConfigDebug()
        {
            if (string.IsNullOrEmpty(Config))
            {
                Config = Configuration.Debug;
                return true;
            }

            return Configuration.IsDebug(Config);
        }

        private string GetUnityPath()
        {
            if (!string.IsNullOrEmpty(UnityOverride))
            {
                Log.LogMessage("Using Unity Override Path: " + UnityOverride);
                if (File.Exists(UnityOverride))
                {
                    return UnityOverride;
                }

                Log.LogWarning("Specified Unity executable could not be found, will attempt to locate with the version number.");
            }

            Log.LogMessage("Find Unity: " + RequiredVersion);
            string path;
            if (UnityAppLocator.TryFindVersion(RequiredVersion, out path))
            {
                Log.LogMessage("Unity Path: " + path);
                return path;
            }

            if (!FindVersionStrict)
                return UnityAppLocator.FindNewestVersion();

            throw new UnityVersionNotInstalled(RequiredVersion);
        }
    }
}