// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: 12/3/2015 1:55:36 PM
// ------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Windows.Input;

namespace SchellBuild.ScriptCreator
{
    public class CreatorViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged = delegate { };

        public string UnityVersion
        {
            get { return _unityVersion; }
            set
            {
                _unityVersion = value;
                FirePropertyChange("UnityVersion");
            }
        }

        public string ProductName
        {
            get { return _productName; }
            set
            {
                _productName = value;
                FirePropertyChange("ProductName");
            }
        }

        public string UnityFolder
        {
            get { return _unityFolder; }
            set
            {
                _unityFolder = value;
                FirePropertyChange("UnityFolder");
            }
        }

        public string ProfileId
        {
            get { return _profileId; }
            set
            {
                _profileId = value;
                FirePropertyChange("ProfileId");
            }
        }

        public string XcodeApp
        {
            get { return _xcodeApp; }
            set
            {
                _xcodeApp = value;
                FirePropertyChange("XcodeApp");
            }
        }

        public ICommand Create
        {
            get
            {
                return new RelayCommand<object>(
                    _ =>
                    {
                        
                    },
                    _ =>
                    {
                        return false;
                    });
            }
        }

        private void FirePropertyChange(string property)
        {
            PropertyChanged(this, new PropertyChangedEventArgs(property));
        }

        private string _unityVersion;
        private string _unityFolder;
        private string _productName;
        private string _profileId;
        private string _xcodeApp;
    }
}
