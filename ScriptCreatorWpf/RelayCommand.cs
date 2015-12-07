// ------------------------------------------------------------------------------
//  Copyright © 2015 Schell Games, LLC. All Rights Reserved.
//
//  Contact: Eric Policaro
//
//  Created: 3/17/2015 3:39:38 PM
//  Original: http://www.codeproject.com/Articles/32101/Exploring-a-Model-View-ViewModel-Application-WPF-P
// ------------------------------------------------------------------------------

using System;
using System.Windows.Input;

namespace SchellBuild.ScriptCreator
{
    public class RelayCommand<T> : ICommand
    {
        public static RelayCommand<T> Empty
        {
            get { return new RelayCommand<T>(_ => { }); }
        }

        public RelayCommand(Action<T> execute) : this(execute, null) { }

        public RelayCommand(Action<T> execute, Predicate<T> canExecute)
        {
            _canExecute = canExecute;
            _execute = execute;
        }

        public bool CanExecute(object parameter)
        {
            return _canExecute == null || _canExecute((T)parameter);
        }

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public void Execute(object parameter)
        {
            RaiseCanExecuteChanged();
            _execute((T)parameter);
            RaiseCanExecuteChanged();
        }

        protected void RaiseCanExecuteChanged()
        {
            CommandManager.InvalidateRequerySuggested();
        }

        private Predicate<T> _canExecute;
        private Action<T> _execute;
    }
}
