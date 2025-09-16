using GhostCall.ViewModels;

namespace GhostCall.Views;

// FIX: Added the 'partial' keyword
public partial class DraftsPage : ContentPage
{
    private readonly MainViewModel _viewModel;
    public DraftsPage(MainViewModel vm)
    {
        InitializeComponent();
        _viewModel = vm;
        BindingContext = _viewModel;
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.SetCurrentPage(this);
        _viewModel.UpdateSelectionState();
    }
}

