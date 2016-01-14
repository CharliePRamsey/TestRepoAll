// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: 10/15/2015 3:11:53 PM
// ------------------------------------------------------------------------------

using System;
using System.Linq;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Build.Framework;

namespace SG.MSBuild.Tasks
{
    public class DeployUpload : Microsoft.Build.Utilities.Task
    {
        [Required]
        public string Url { get; set; }

        [Required]
        public string SourceDirectory { get; set; }

        [Required]
        public string Platform { get; set; }

        [Required]
        public string Config { get; set; }

        public string FileParameter { get; set; }

        public string ConfigParameter { get; set; }

        public DeployUpload()
        {
            FileParameter = "app_name";
            ConfigParameter = "config";
        }

        public override bool Execute()
        {
            if (!ValidateConfig())
            {
                Log.LogError("[Deploy] Configuration not valid ({0}), must be release or debug", Config);
                return false;
            }

            if (!ValidatePlatform())
            {
                Log.LogError("[Deploy] Platform not valid ({0}), must be iOS or Android", Platform);
                return false;
            }

            var dir = new DirectoryInfo(SourceDirectory);
            if (!dir.Exists)
            {
                Log.LogError("[Deploy] {0}, does not exist", dir);
                return false;
            }

            FileInfo appFile = GetAppFile(dir);
            if (appFile == null)
            {
                Log.LogError("[Deploy] No {0} app found in the given folder '{1}'", Platform, SourceDirectory);
                return false;
            }

            Log.LogMessage(MessageImportance.High, "[Deploy] Uploading {0} to {1}", appFile, Url);
            return UploadFile(appFile);
        }

        private bool UploadFile(FileInfo appFile)
        {
            using (var formData = new MultipartFormDataContent())
            using (var stream = File.OpenRead(appFile.FullName))
            {
                ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };

                HttpContent configContent = new StringContent(Config.ToLower());
                formData.Add(configContent, ConfigParameter);

                HttpContent fileContent = new StreamContent(stream);
                formData.Add(fileContent, FileParameter, appFile.Name);

                using (var client = new HttpClient())
                {
                    try
                    {
                        client.Timeout = TimeSpan.FromMilliseconds(-1.0);
                        HttpResponseMessage response = client.PostAsync(Url, formData).Result;
                        Log.LogMessage(response.Content.ReadAsStringAsync().Result);
                        return response.IsSuccessStatusCode;
                    }
                    catch (TaskCanceledException exception)
                    {
                        Log.LogError("TASK CANCELED");
                        Log.LogErrorFromException(exception);
                        return false;
                    }
                    catch (OperationCanceledException exception)
                    {
                        Log.LogError("OPERATION CANCELED");
                        Log.LogErrorFromException(exception);
                        return false;
                    }
                    catch (TimeoutException exception)
                    {
                        Log.LogError("TIMEOUT");
                        Log.LogErrorFromException(exception);
                        return false;
                    }
                    catch (Exception exception)
                    {
                        Log.LogErrorFromException(exception);
                        return false;
                    }
                }
            }
        }

        private bool ValidatePlatform()
        {
            return Enum.TryParse(Platform, true, out _mobilePlatform);
        }

        private bool ValidateConfig()
        {
            return Configuration.IsValid(Config);
        }

        private FileInfo GetAppFile(DirectoryInfo dir)
        {
            if (MobilePlatform.iOS == _mobilePlatform)
            {
                return GetFirstFile(dir, "*.ipa");
            }
            
            if (MobilePlatform.Android == _mobilePlatform)
            {
                return GetFirstFile(dir, "*.apk");
            }

            throw new Exception("Platform is not valid, make sure everything parsed correctly.");
        }

        private FileInfo GetFirstFile(DirectoryInfo dir, string pattern)
        {
            return dir.EnumerateFiles(pattern, SearchOption.TopDirectoryOnly)
                      .FirstOrDefault(); 
        }

        private MobilePlatform _mobilePlatform;
    }
}
