//
// FILE          : ViewModelBase.cs
// PROJECT       : SENG3020 - FDMS Term Project (Milestone 2)
// PROGRAMMER    : Juan Felipe Montero Cortes, Kevin Napoles Paneque, Halvin Silva Mayes
// FIRST VERSION : 2026-12-05
//

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FDMS.GroundTerminal.ViewModels
{
    /*
     * NAME    : ViewModelBase
     * PURPOSE : Base class for ViewModels in MVVM. Raises PropertyChanged so when a
     *           property changes WPF data binds and the View updates.
     */
    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        //
        // FUNCTION    : SetProperty
        // DESCRIPTION : Sets a backing field and raises PropertyChanged if the values
        //               differ.
        // PARAMETERS  : ref T field          : the backing field
        //               T value              : the new value
        //               string? propertyName : the property name (filled in by the compiler)
        // RETURNS     : bool : true if the value changed
        //
        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return false;
            }

            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        //
        // FUNCTION    : OnPropertyChanged
        // DESCRIPTION : Raises PropertyChanged for a property.
        // PARAMETERS  : string? propertyName : the property name
        // RETURNS     : none
        //
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            if (PropertyChanged != null)
            {
                PropertyChanged.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
