// ------------------------------------------------------------------------------
// Copyright © 2018 Schell Games, LLC. All Rights Reserved.
// 
// Contact: Eric Policaro
// 
// Created: 01/19/2018 2:29 PM
// ------------------------------------------------------------------------------

using System;
using System.Diagnostics;

namespace SG.MSBuild
{
    public class LoggedProcess : IDisposable
    {
        /// <summary>
        /// Initializes a new instance of <see cref="LoggedProcess"/>
        /// </summary>
        /// <param name="path">Path to the program executable</param>
        /// <param name="args">Command line arguments to pass in</param>
        public LoggedProcess(string path, string args)
        {
            _process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    FileName = path,
                    Arguments = args
                }
            };
        }

        /// <summary>
        /// Gets or Sets the process/program working directory.
        /// </summary>
        public string WorkingDirectory
        {
            get{ return _process.StartInfo.WorkingDirectory; }
            set { _process.StartInfo.WorkingDirectory = value; }
        }

        /// <summary>
        /// Sets the output handler for process console logging
        /// </summary>
        public DataReceivedEventHandler OutputHandler
        {
            set
            {
                if (_output != null)
                {
                    _process.OutputDataReceived -= _output;
                }

                _process.OutputDataReceived += value;
                _output = value;
            }
            
        }

        /// <summary>
        /// Sets the output handler for process errror logging
        /// </summary>
        public DataReceivedEventHandler ErrorHandler
        {
            set
            {
                if (_error != null)
                {
                    _process.ErrorDataReceived -= _error;
                }

                _process.ErrorDataReceived += value;
                _error = value;
            }
        }

        /// <summary>
        /// Start the process
        /// </summary>
        /// <returns>True if process exited with 0</returns>
        public bool Start()
        {
            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
            _process.WaitForExit();

            return _process.ExitCode == 0;
        }

        public void Dispose()
        {
            _process.Dispose();
        }

        private DataReceivedEventHandler _output;
        private DataReceivedEventHandler _error;
        private readonly Process _process;
    }
}