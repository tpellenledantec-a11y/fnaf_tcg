using FnafTCG.Modeles;
using FnafTCG.Services;

namespace FnafTCG.Vues;

public partial class OfferReservationPage : ContentPage
{
    private bool _charge;
    public OfferReservationPage() => InitializeComponent();
    protected override async void OnAppearing()
    {
        base.OnAppearing(); if (_charge) return; _charge = true; Chargement.IsVisible = Chargement.IsRunning = true;
        try { CartePicker.ItemsSource = await ServiceApi.Instance.ObtenirCartesAsync(); if (CartePicker.ItemsSource is System.Collections.Generic.IList<Carte> cartes && cartes.Count > 0) CartePicker.SelectedIndex = 0; }
        catch (Exception ex) { MessageLabel.Text = ex.Message; }
        finally { Chargement.IsRunning = Chargement.IsVisible = false; }
    }
    private void OnCardChanged(object sender, EventArgs e)
    {
        if (CartePicker.SelectedItem is not Carte carte) return; CarteImage.Source = carte.ImageUrl;
        CarteInfo.Text = $"{carte.Libelle}\nRareté : {carte.Rarete} · Cotation : {carte.Quote?.PriceText ?? "indisponible"}";
    }
    private async void OnConfirmPurchaseClicked(object sender, EventArgs e)
        => await DisplayAlert("Aucun achat effectué", "L’API actuelle ne propose pas de réservation ni de paiement. Aucune transaction n’a été lancée.", "OK");
}
