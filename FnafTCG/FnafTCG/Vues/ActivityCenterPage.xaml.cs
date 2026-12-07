namespace FnafTCG.Vues;

public partial class ActivityCenterPage : ContentPage
{
    public ActivityCenterPage()
    {
        InitializeComponent();
    }

    private async void OnCreateOrderClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CreateConditionalOrderPage));
    }
    private async void OnOpenAutomaticOrdersClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(AutomaticOrdersPage));
    }

    private async void OnOpenGiftCardClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(GiftCardPage));
    }

}
