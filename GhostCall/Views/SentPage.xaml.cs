using GhostCall.ViewModels;

namespace GhostCall.Views;

public partial class SentPage : ContentPage
{
    private readonly MainViewModel _viewModel;
    public SentPage(MainViewModel vm)
    {
        InitializeComponent();
        _viewModel = vm;
        BindingContext = _viewModel;
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.SetCurrentPage(this);
    }
}

