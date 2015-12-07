// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: 12/3/2015 1:59:53 PM
// ------------------------------------------------------------------------------
namespace SchellBuild.ScriptCreator
{
    /// <summary>
    /// Template replacement constants
    /// </summary>
    public class Tokens
    {
        public static string UnityVersion 
        {
            get { return "{{UNITY_VERSION}}"; }
        }

        public static string ProductName
        {
            get { return "{{PRODUCT_NAME}}"; }
        }

        public static string UnityFolder
        {
            get { return "{{UNITY_FOLDER}}"; }
        }

        public static string ProfileId
        {
            get { return "{{PROFILE_UUID}}"; }
        }

        public static string XcodeApp
        {
            get { return "{{XCODE_APP}}"; }
        }

        public static string ThisFileName
        {
            get { return "{{THIS_FILE_NAME}}"; }
        }
    }
}
