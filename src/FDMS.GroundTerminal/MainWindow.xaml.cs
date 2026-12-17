//
// FILE          : MainWindow.xaml.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.Windows;

namespace FDMS.GroundTerminal
{
    /*
     * NAME    : MainWindow
     * PURPOSE : The Ground Terminal interface (the View in MVVM). The behaviour is in
     *           MainViewModel and SearchViewModel via data binding. The code-behind only
     *           loads the XAML.
     */
    public partial class MainWindow : Window
    {
        //
        // FUNCTION    : MainWindow
        // DESCRIPTION : Loads the window layout.
        // PARAMETERS  : none
        // RETURNS     : none
        //
        public MainWindow()
        {
            InitializeComponent();
        }
    }
}
