namespace FnafTCG.Vues;

public partial class CreateSaleOfferPage : ContentPage
{
    public CreateSaleOfferPage()
    {
        InitializeComponent();
    }

    private async void OnCreateOrderClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CreateConditionalOrderPage));
    }
    private async void OnBackToCollectionClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CartesPage));
    }

    private async void OnPublishOfferClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Publication indisponible", "L’écran est prêt, mais aucune route API de publication d’offre n’est définie dans le projet fourni.", "OK");
    }

}
