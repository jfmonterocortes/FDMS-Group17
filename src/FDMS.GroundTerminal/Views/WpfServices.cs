//
// FILE          : WpfServices.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.Windows;
using System.Windows.Threading;
using FDMS.GroundTerminal.ViewModels;
using Microsoft.Win32;

namespace FDMS.GroundTerminal.Views
{
    /*
     * NAME    : WpfUiDispatcher
     * PURPOSE : A UiDispatcher that queues work on the GUI thread.
     */
    public sealed class WpfUiDispatcher : IUiDispatcher
    {
        private readonly Dispatcher dispatcher;

        //
        // FUNCTION    : WpfUiDispatcher
        // DESCRIPTION : Wraps the application dispatcher.
        // PARAMETERS  : Dispatcher dispatcher : the GUI thread dispatcher
        // RETURNS     : none
        //
        public WpfUiDispatcher(Dispatcher dispatcher)
        {
            if (dispatcher == null)
            {
                throw new ArgumentNullException(nameof(dispatcher));
            }

            this.dispatcher = dispatcher;
        }

        //
        // FUNCTION    : Post
        // DESCRIPTION : Queues an action on the GUI thread without waiting.
        // PARAMETERS  : Action action : the work to run
        // RETURNS     : none
        //
        public void Post(Action action)
        {
            if (!dispatcher.HasShutdownStarted)
            {
                dispatcher.BeginInvoke(action);
            }
        }
    }

    /*
     * NAME    : WpfDialogService
     * PURPOSE : An IDialogService with a Windows save file dialog and a Windows message
     *           box.
     */
    public sealed class WpfDialogService : IDialogService
    {
        private const string kDialogTitle = "FDMS Ground Terminal";
        private const string kFileFilter = "Telemetry files (*.dat)|*.dat|Text files (*.txt)|*.txt|All files (*.*)|*.*";

        //
        // FUNCTION    : AskSavePath
        // DESCRIPTION : Shows the save file dialog.
        // PARAMETERS  : string suggestedName : the file name to propose
        // RETURNS     : string? : the chosen path, or null if cancelled
        //
        public string? AskSavePath(string suggestedName)
        {
            SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Export search results",
                FileName = suggestedName,
                Filter = kFileFilter,
                OverwritePrompt = true
            };

            bool? userClickedSave = dialog.ShowDialog();

            if (userClickedSave == true)
            {
                return dialog.FileName;
            }
            else
            {
                return null;
            }
        }

        //
        // FUNCTION    : ShowError
        // DESCRIPTION : Shows an error message box.
        // PARAMETERS  : string message : the message
        // RETURNS     : none
        //
        public void ShowError(string message)
        {
            MessageBox.Show(message, kDialogTitle, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
