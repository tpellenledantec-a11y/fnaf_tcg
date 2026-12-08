using System.Globalization;
using FnafTCG.Modeles;
using FnafTCG.Services;

namespace FnafTCG.Vues;

public partial class CreateConditionalOrderPage : ContentPage
{
    private bool _charge;
    private bool _enregistrement;

    public CreateConditionalOrderPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_charge) return;
        _charge = true;
        DefinirChargement(true);
        try
        {
            CartePicker.ItemsSource = await ServiceApi.Instance.ObtenirCartesAsync();
            if (CartePicker.Items.Count > 0) CartePicker.SelectedIndex = 0;
        }
        catch (Exception ex) { MessageLabel.Text = $"Impossible de charger le catalogue : {ex.Message}"; }
        finally { DefinirChargement(false); }
    }

    private void OnCardChanged(object sender, EventArgs e)
    {
        if (CartePicker.SelectedItem is not Carte carte) return;
        CarteImage.Source = carte.ImageUrl;
        CarteInfo.Text = $"{carte.Libelle}\nRareté : {carte.Rarete} · Dernière cotation : {carte.Quote?.PriceText ?? "indisponible"}";
    }

    private void DefinirChargement(bool actif)
    {
        Chargement.IsVisible = actif;
        Chargement.IsRunning = actif;
        EnregistrerButton.IsEnabled = !actif;
    }

    private async void OnActivateOrderClicked(object sender, EventArgs e)
    {
        if (_enregistrement) return;
        if (CartePicker.SelectedItem is not Carte carte)
        {
            MessageLabel.Text = "Sélectionne une carte.";
            return;
        }
        string seuilTexte = PrixEntry.Text?.Trim().Replace(',', '.') ?? "";
        if (!decimal.TryParse(seuilTexte, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal seuil) || seuil <= 0)
        {
            MessageLabel.Text = "Saisis un seuil supérieur à zéro.";
            return;
        }
        if (!int.TryParse(QuantiteEntry.Text?.Trim(), out int quantite) || quantite < 1)
        {
            MessageLabel.Text = "La quantité doit être un nombre entier supérieur ou égal à 1.";
            return;
        }

        string type = ConditionPicker.SelectedIndex == 1 ? "SELL" : "BUY";
        _enregistrement = true;
        DefinirChargement(true);
        try
        {
            var demande = new DemandeCreationOrdreConditionnel
            {
                Type = type,
                IdentifiantCarte = carte.Identifiant,
                IdentifiantExemplaire = null,
                Seuil = seuil,
                Quantite = quantite,
                ExpireLe = null
            };
            await ServiceApi.Instance.CreerOrdreConditionnelAsync(demande);
            await DisplayAlert("Ordre créé", "Le serveur a accepté et enregistré ton ordre conditionnel.", "OK");
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex) { MessageLabel.Text = $"Création impossible : {ex.Message}"; }
        finally { _enregistrement = false; DefinirChargement(false); }
    }
}
