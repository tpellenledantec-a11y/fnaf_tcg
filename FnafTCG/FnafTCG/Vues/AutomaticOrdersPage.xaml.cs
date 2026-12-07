namespace FnafTCG.Vues;

public partial class AutomaticOrdersPage : ContentPage
{
    public AutomaticOrdersPage()
    {
        InitializeComponent();
    }

    private async void OnCreateOrderClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CreateConditionalOrderPage));
    }
}
