using System.Globalization;
using FnafTCG.Modeles;
using FnafTCG.Services;
using System.Collections.ObjectModel;

namespace FnafTCG.Vues;

public partial class CreateSaleOfferPage : ContentPage
{
    private readonly ObservableCollection<CartePossedee> _cartes = new();
    private bool _chargementEffectue;

    public CreateSaleOfferPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_chargementEffectue) return;
        _chargementEffectue = true;
        Chargement.IsVisible = Chargement.IsRunning = true;
        try
        {
            foreach (var carte in await ServiceApi.Instance.RecupererCartesPossedeesAsync())
                _cartes.Add(carte);
            CartePicker.ItemsSource = _cartes;
            if (_cartes.Count > 0) CartePicker.SelectedIndex = 0;
            else MessageLabel.Text = "Aucune carte possédée n’est disponible à la vente.";
        }
        catch (Exception ex) { MessageLabel.Text = ex.Message; }
        finally { Chargement.IsRunning = Chargement.IsVisible = false; }
    }

    private void OnCarteSelectionChanged(object sender, EventArgs e)
    {
        if (CartePicker.SelectedItem is not CartePossedee copie) return;
        CarteImage.Source = copie.Carte.ImageUrl;
        CarteDescription.Text = $"{copie.Carte.Libelle}\nRareté : {copie.Carte.Rarete} · Exemplaire : {copie.Identifiant}\nValeur actuelle : {copie.ValeurActuelle:N2} CRD";
    }

    private async void OnPublishOfferClicked(object sender, EventArgs e)
    {
        if (CartePicker.SelectedItem is not CartePossedee copie)
        { MessageLabel.Text = "Choisis d’abord une carte de ta collection."; return; }
        var texte = PrixEntry.Text?.Trim().Replace(',', '.') ?? "";
        if (!decimal.TryParse(texte, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var prix) || prix <= 0)
        { MessageLabel.Text = "Saisis un prix supérieur à zéro."; return; }
        Chargement.IsVisible = Chargement.IsRunning = true;
        try
        {
            var offre = await ServiceApi.Instance.CreerOffreAsync(copie.Identifiant, prix);
            MessageLabel.Text = offre == null ? "Le serveur n’a pas retourné l’offre." : $"Offre créée : {offre.Prix:N2} CRD.";
        }
        catch (Exception ex) { MessageLabel.Text = ex.Message; }
        finally { Chargement.IsRunning = Chargement.IsVisible = false; }
    }
}
