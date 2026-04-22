using IdleLock.App.Presentation;
using Microsoft.Maui.Controls;

namespace IdleLock.App;

public sealed partial class MediaAppPickerPage : ContentPage
{
    public MediaAppPickerPage(MediaAppPickerViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
