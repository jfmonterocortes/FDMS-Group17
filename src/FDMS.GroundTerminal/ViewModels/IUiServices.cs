//
// FILE          : IUiServices.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

namespace FDMS.GroundTerminal.ViewModels
{
    /*
     * NAME    : IUiDispatcher
     * PURPOSE : Code that is run on the GUI thread. Packets arrive via socket threads but
     *           WPF collections can only be updated on the GUI thread.
     */
    public interface IUiDispatcher
    {
        //
        // FUNCTION    : Post
        // DESCRIPTION : Queues an action to be run on the GUI thread.
        // PARAMETERS  : Action action : the work to run
        // RETURNS     : none
        //
        void Post(Action action);
    }

    /*
     * NAME    : IDialogService
     * PURPOSE : Dialogs used by ViewModels (error message, save file). These are provided
     *           via an interface so ViewModels do not create windows.
     */
    public interface IDialogService
    {
        //
        // FUNCTION    : AskSavePath
        // DESCRIPTION : Asks the user for a location to save a file.
        // PARAMETERS  : string suggestedName : the file name to propose
        // RETURNS     : string? : the chosen path, or null if cancelled
        //
        string? AskSavePath(string suggestedName);

        //
        // FUNCTION    : ShowError
        // DESCRIPTION : Shows an error message to the user.
        // PARAMETERS  : string message : the message
        // RETURNS     : none
        //
        void ShowError(string message);
    }
}
