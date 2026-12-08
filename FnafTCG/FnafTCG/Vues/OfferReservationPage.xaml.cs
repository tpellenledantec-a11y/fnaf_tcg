using FnafTCG.Modeles;
using FnafTCG.Services;

namespace FnafTCG.Vues;

public partial class OfferReservationPage : ContentPage
{
    private bool _charge;
    private bool _operationEnCours;

    public OfferReservationPage() => InitializeComponent();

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
            else MessageLabel.Text = "Aucune carte n’est disponible dans le catalogue.";
        }
        catch (Exception ex) { MessageLabel.Text = $"Impossible de charger le catalogue : {ex.Message}"; }
        finally { DefinirChargement(false); }
    }

    private async void OnCardChanged(object sender, EventArgs e)
    {
        if (CartePicker.SelectedItem is not Carte carte) return;
        CarteImage.Source = carte.ImageUrl;
        CarteInfo.Text = $"{carte.Libelle}\nRareté : {carte.Rarete} · Cotation : {carte.Quote?.PriceText ?? "indisponible"}";
        await ChargerOffresAsync(carte);
    }

    private async Task ChargerOffresAsync(Carte carte)
    {
        DefinirChargement(true);
        try
        {
            var offres = await ServiceApi.Instance.RecupererOffresCarteAsync(carte.Identifiant);
            var disponibles = offres.Where(o =>
                !string.Equals(o.Statut, "SOLD", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(o.Statut, "CANCELLED", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(o.Statut, "RESERVED", StringComparison.OrdinalIgnoreCase)).ToList();
            OffrePicker.ItemsSource = disponibles;
            OffrePicker.SelectedIndex = disponibles.Count > 0 ? 0 : -1;
            MessageLabel.Text = disponibles.Count == 0
                ? "Aucune offre disponible pour cette carte."
                : $"{disponibles.Count} offre(s) disponible(s). Sélectionne un vendeur.";
        }
        catch (Exception ex)
        {
            OffrePicker.ItemsSource = null;
            MessageLabel.Text = $"Impossible de récupérer les offres : {ex.Message}";
        }
        finally { DefinirChargement(false); }
    }

    private void DefinirChargement(bool actif)
    {
        Chargement.IsVisible = actif;
        Chargement.IsRunning = actif;
        ReserverButton.IsEnabled = !actif;
        AcheterButton.IsEnabled = !actif;
    }

    private async void OnReserveClicked(object sender, EventArgs e)
    {
        if (_operationEnCours) return;
        if (OffrePicker.SelectedItem is not Offre offre)
        {
            MessageLabel.Text = "Sélectionne une offre disponible.";
            return;
        }
        bool confirmer = await DisplayAlert("Réserver l’offre", "L’offre sera réservée pendant 5 minutes.", "Réserver", "Annuler");
        if (!confirmer) return;

        _operationEnCours = true;
        DefinirChargement(true);
        try
        {
            var reservation = await ServiceApi.Instance.ReserverOffreAsync(offre.Identifiant, 5);
            MessageLabel.Text = reservation?.ExpireLe is DateTimeOffset fin
                ? $"Offre réservée jusqu’au {fin.ToLocalTime():HH:mm:ss}."
                : "La réservation a été créée par le serveur pour 5 minutes.";
        }
        catch (Exception ex) { MessageLabel.Text = $"Réservation impossible : {ex.Message}"; }
        finally { _operationEnCours = false; DefinirChargement(false); }
    }

    private async void OnConfirmPurchaseClicked(object sender, EventArgs e)
    {
        if (_operationEnCours) return;
        if (OffrePicker.SelectedItem is not Offre offre)
        {
            MessageLabel.Text = "Sélectionne une offre disponible.";
            return;
        }
        bool confirmer = await DisplayAlert("Confirmer l’achat",
            $"Acheter cette offre pour {offre.Prix:N2} CRD ?", "Acheter", "Annuler");
        if (!confirmer) return;

        _operationEnCours = true;
        DefinirChargement(true);
        try
        {
            await ServiceApi.Instance.AcheterOffreAsync(offre.Identifiant);
            MessageLabel.Text = "Achat confirmé par le serveur.";
            if (CartePicker.SelectedItem is Carte carte) await ChargerOffresAsync(carte);
        }
        catch (Exception ex) { MessageLabel.Text = $"Achat impossible : {ex.Message}"; }
        finally { _operationEnCours = false; DefinirChargement(false); }
    }
}
