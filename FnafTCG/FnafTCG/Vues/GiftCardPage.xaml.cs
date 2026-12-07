namespace FnafTCG.Vues;

public partial class GiftCardPage : ContentPage
{
    public GiftCardPage()
    {
        InitializeComponent();
    }

    private async void OnCreateOrderClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CreateConditionalOrderPage));
    }
    private async void OnSendGiftClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Envoi indisponible", "Aucune route API de transfert ou de cadeau n’est présente dans le projet fourni. Aucun cadeau n’a été envoyé.", "OK");
    }

}
