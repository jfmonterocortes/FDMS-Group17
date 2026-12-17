//
// FILE          : RelayCommand.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.Windows.Input;

namespace FDMS.GroundTerminal.ViewModels
{
    /*
     * NAME    : RelayCommand
     * PURPOSE : An ICommand that runs a delegate. This allows buttons to be bound to
     *           ViewModel methods rather than code-behind event handlers.
     */
    public sealed class RelayCommand : ICommand
    {
        private readonly Action execute;
        private readonly Func<bool>? canExecute;

        public event EventHandler? CanExecuteChanged;

        //
        // FUNCTION    : RelayCommand
        // DESCRIPTION : Creates the command.
        // PARAMETERS  : Action execute         : what the command does
        //               Func<bool>? canExecute : whether it is enabled (optional)
        // RETURNS     : none
        //
        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            if (execute == null)
            {
                throw new ArgumentNullException(nameof(execute));
            }

            this.execute = execute;
            this.canExecute = canExecute;
        }

        //
        // FUNCTION    : CanExecute
        // DESCRIPTION : Tells the button whether it is enabled.
        // PARAMETERS  : object? parameter : not used
        // RETURNS     : bool : true if the command can run
        //
        public bool CanExecute(object? parameter)
        {
            return canExecute == null || canExecute();
        }

        //
        // FUNCTION    : Execute
        // DESCRIPTION : Runs the command.
        // PARAMETERS  : object? parameter : not used
        // RETURNS     : none
        //
        public void Execute(object? parameter)
        {
            execute();
        }

        //
        // FUNCTION    : RaiseCanExecuteChanged
        // DESCRIPTION : Asks the view to check CanExecute again.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void RaiseCanExecuteChanged()
        {
            if (CanExecuteChanged != null)
            {
                CanExecuteChanged.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /*
     * NAME    : AsyncRelayCommand
     * PURPOSE : ICommand for asynchronous actions such as a database search. The command is
     *           disabled while running so the command cannot be started twice.
     */
    public sealed class AsyncRelayCommand : ICommand
    {
        private readonly Func<Task> execute;
        private readonly Func<bool>? canExecute;
        private bool isRunning = false;

        public event EventHandler? CanExecuteChanged;

        //
        // FUNCTION    : AsyncRelayCommand
        // DESCRIPTION : Creates the command.
        // PARAMETERS  : Func<Task> execute     : the asynchronous work
        //               Func<bool>? canExecute : whether it is enabled (optional)
        // RETURNS     : none
        //
        public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
        {
            if (execute == null)
            {
                throw new ArgumentNullException(nameof(execute));
            }

            this.execute = execute;
            this.canExecute = canExecute;
        }

        //
        // FUNCTION    : CanExecute
        // DESCRIPTION : Tells the button whether it is enabled.
        // PARAMETERS  : object? parameter : not used
        // RETURNS     : bool : true if the command is idle and allowed to run
        //
        public bool CanExecute(object? parameter)
        {
            return !isRunning && (canExecute == null || canExecute());
        }

        //
        // FUNCTION    : Execute
        // DESCRIPTION : Starts the command from the view.
        // PARAMETERS  : object? parameter : not used
        // RETURNS     : none
        //
        public async void Execute(object? parameter)
        {
            await ExecuteAsync().ConfigureAwait(true);
        }

        //
        // FUNCTION    : ExecuteAsync
        // DESCRIPTION : Runs the command and waits for it to complete (used in unit tests).
        // PARAMETERS  : none
        // RETURNS     : Task : completes when the work is done
        //
        public async Task ExecuteAsync()
        {
            if (!CanExecute(null))
            {
                return;
            }

            isRunning = true;
            RaiseCanExecuteChanged();

            try
            {
                await execute().ConfigureAwait(true);
            }
            finally
            {
                isRunning = false;
                RaiseCanExecuteChanged();
            }
        }

        //
        // FUNCTION    : RaiseCanExecuteChanged
        // DESCRIPTION : Asks the view to check CanExecute again.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public void RaiseCanExecuteChanged()
        {
            if (CanExecuteChanged != null)
            {
                CanExecuteChanged.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
