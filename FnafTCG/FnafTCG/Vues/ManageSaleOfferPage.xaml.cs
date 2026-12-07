namespace FnafTCG.Vues;

public partial class ManageSaleOfferPage : ContentPage
{
    public ManageSaleOfferPage()
    {
        InitializeComponent();
    }

    private async void OnCreateOrderClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CreateConditionalOrderPage));
    }
    private async void OnUpdateOfferClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Modification indisponible", "Aucune route API de modification d’offre n’est définie pour cette page.", "OK");
    }

    private async void OnRemoveOfferClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Retrait indisponible", "Aucune route API de retrait d’offre n’est raccordée à cette page.", "OK");
    }

}
