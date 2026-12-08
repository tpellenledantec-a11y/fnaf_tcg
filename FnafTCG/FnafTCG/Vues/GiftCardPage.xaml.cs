using FnafTCG.Modeles;
using FnafTCG.Services;

namespace FnafTCG.Vues;

public partial class GiftCardPage : ContentPage
{
    private bool _charge;
    private bool _envoiEnCours;

    public GiftCardPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_charge) return;
        _charge = true;
        DefinirChargement(true);
        try
        {
            CartePicker.ItemsSource = await ServiceApi.Instance.RecupererCartesPossedeesAsync();
            if (CartePicker.Items.Count > 0) CartePicker.SelectedIndex = 0;
            else MessageLabel.Text = "Ton portefeuille ne contient aucune carte à offrir.";
        }
        catch (Exception ex) { MessageLabel.Text = $"Impossible de charger la collection : {ex.Message}"; }
        finally { DefinirChargement(false); }
    }

    private void OnCardChanged(object sender, EventArgs e)
    {
        if (CartePicker.SelectedItem is not CartePossedee copie) return;
        CarteImage.Source = Uri.TryCreate(copie.Carte.ImageUrl, UriKind.Absolute, out var imageUri) ? imageUri : null;
        CarteInfo.Text = $"{copie.Carte.Libelle} · {copie.Carte.Rarete} · Valeur {copie.ValeurActuelle:N2} CRD";
    }

    private void DefinirChargement(bool actif)
    {
        Chargement.IsVisible = actif;
        Chargement.IsRunning = actif;
        EnvoyerButton.IsEnabled = !actif;
    }

    private async void OnSendGiftClicked(object sender, EventArgs e)
    {
        if (_envoiEnCours) return;
        if (CartePicker.SelectedItem is not CartePossedee copie)
        {
            MessageLabel.Text = "Sélectionne une carte de ta collection.";
            return;
        }
        string destinataire = DestinataireEntry.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(destinataire))
        {
            MessageLabel.Text = "Indique le nom d’utilisateur du destinataire.";
            return;
        }

        bool confirmer = await DisplayAlert("Envoyer cette carte ?",
            $"Tu vas offrir {copie.Carte.Libelle} à {destinataire}. Cette action sera envoyée au serveur.",
            "Envoyer", "Annuler");
        if (!confirmer) return;

        _envoiEnCours = true;
        DefinirChargement(true);
        try
        {
            await ServiceApi.Instance.EnvoyerCadeauAsync(copie.Identifiant, destinataire);
            MessageLabel.Text = $"Le cadeau a été envoyé à {destinataire}.";
            DestinataireEntry.Text = string.Empty;
            CartePicker.SelectedItem = null;
            CarteImage.Source = null;
            CarteInfo.Text = string.Empty;
            CartePicker.ItemsSource = await ServiceApi.Instance.RecupererCartesPossedeesAsync();
            if (CartePicker.Items.Count > 0) CartePicker.SelectedIndex = 0;
        }
        catch (Exception ex) { MessageLabel.Text = $"Envoi impossible : {ex.Message}"; }
        finally { _envoiEnCours = false; DefinirChargement(false); }
    }
}
