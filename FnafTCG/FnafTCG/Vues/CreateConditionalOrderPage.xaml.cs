using FnafTCG.Modeles;
using FnafTCG.Services;

namespace FnafTCG.Vues;

public partial class CreateConditionalOrderPage : ContentPage
{
    private bool _charge;
    public CreateConditionalOrderPage() => InitializeComponent();
    protected override async void OnAppearing()
    {
        base.OnAppearing(); if (_charge) return; _charge = true;
        Chargement.IsVisible = Chargement.IsRunning = true;
        try { CartePicker.ItemsSource = await ServiceApi.Instance.ObtenirCartesAsync(); if (CartePicker.ItemsSource is System.Collections.Generic.IList<Carte> cartes && cartes.Count > 0) CartePicker.SelectedIndex = 0; }
        catch (Exception ex) { MessageLabel.Text = ex.Message; }
        finally { Chargement.IsRunning = Chargement.IsVisible = false; }
    }
    private void OnCardChanged(object sender, EventArgs e)
    {
        if (CartePicker.SelectedItem is not Carte carte) return;
        CarteImage.Source = carte.ImageUrl;
        CarteInfo.Text = $"{carte.Libelle}\nRareté : {carte.Rarete} · Dernière cotation : {carte.Quote?.PriceText ?? "indisponible"}";
    }
    private async void OnActivateOrderClicked(object sender, EventArgs e)
        => await DisplayAlert("Fonction non disponible", "Les cartes sont chargées depuis le catalogue de l’API, mais aucune route API de création d’ordre conditionnel n’existe dans le projet.", "OK");
}
