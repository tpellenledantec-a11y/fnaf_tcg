namespace FnafTCG.Vues;

public partial class OfferReservationPage : ContentPage
{
    public OfferReservationPage()
    {
        InitializeComponent();
    }

    private async void OnCreateOrderClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CreateConditionalOrderPage));
    }
    private async void OnConfirmPurchaseClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Confirmation indisponible", "L’API de réservation et de paiement n’est pas présente dans le projet fourni. Aucune transaction n’a été effectuée.", "OK");
    }

}
