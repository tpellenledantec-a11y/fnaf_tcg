using FnafTCG.Modeles;
using FnafTCG.Services;

namespace FnafTCG.Vues;

public partial class GiftCardPage : ContentPage
{
    private bool _charge;
    public GiftCardPage() => InitializeComponent();
    protected override async void OnAppearing()
    {
        base.OnAppearing(); if (_charge) return; _charge = true; Chargement.IsVisible = Chargement.IsRunning = true;
        try { CartePicker.ItemsSource = await ServiceApi.Instance.RecupererCartesPossedeesAsync(); if (CartePicker.Items.Count > 0) CartePicker.SelectedIndex = 0; }
        catch (Exception ex) { MessageLabel.Text = ex.Message; }
        finally { Chargement.IsRunning = Chargement.IsVisible = false; }
    }
    private void OnCardChanged(object sender, EventArgs e)
    {
        if (CartePicker.SelectedItem is not CartePossedee copie) return; CarteImage.Source = copie.Carte.ImageUrl;
        CarteInfo.Text = $"{copie.Carte.Libelle} · {copie.Carte.Rarete} · Valeur {copie.ValeurActuelle:N2} CRD";
    }
    private async void OnSendGiftClicked(object sender, EventArgs e)
        => await DisplayAlert("Envoi indisponible", "Le projet fourni ne contient pas de route API de transfert ou de cadeau. Aucun exemplaire n’a été transféré.", "OK");
}
