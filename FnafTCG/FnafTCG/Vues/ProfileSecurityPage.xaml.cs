namespace FnafTCG.Vues;

public partial class ProfileSecurityPage : ContentPage
{
    public ProfileSecurityPage()
    {
        InitializeComponent();
    }

    private async void OnCreateOrderClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CreateConditionalOrderPage));
    }
}
