using System.Collections.ObjectModel;
using System.Globalization;
using FnafTCG.Modeles;
using FnafTCG.Services;

namespace FnafTCG.Vues;

public sealed class OffreCarteItem
{
    public CartePossedee Carte { get; init; } = new();
    public Offre Offre { get; set; } = new();
}

public partial class ManageSaleOfferPage : ContentPage
{
    private readonly ObservableCollection<OffreCarteItem> _offres = new();
    private OffreCarteItem? _selectionOffre;
    private bool _chargement;

    public ManageSaleOfferPage()
    {
        InitializeComponent();
        OffresCollection.ItemsSource = _offres;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ChargerOffresAsync();
    }

    private void DefinirChargement(bool actif) { Chargement.IsVisible = actif; Chargement.IsRunning = actif; }

    private async Task ChargerOffresAsync()
    {
        if (_chargement) return;
        _chargement = true; DefinirChargement(true);
        try
        {
            _offres.Clear(); _selectionOffre = null;
            PrixEntry.Text = string.Empty; PrixEntry.IsEnabled = false; ModifierButton.IsEnabled = false; RetirerButton.IsEnabled = false;
            var copies = await ServiceApi.Instance.RecupererCartesPossedeesAsync();
            int erreurs = 0;
            foreach (var copie in copies)
            {
                try
                {
                    var offre = await ServiceApi.Instance.RecupererOffreAsync(copie);
                    if (offre != null && !offre.Statut.Equals("CANCELLED", StringComparison.OrdinalIgnoreCase) && !offre.Statut.Equals("SOLD", StringComparison.OrdinalIgnoreCase))
                        _offres.Add(new OffreCarteItem { Carte = copie, Offre = offre });
                }
                catch { erreurs++; }
            }
            NombreOffresLabel.Text = _offres.Count == 1 ? "1 offre" : $"{_offres.Count} offres";
            MessageLabel.Text = erreurs > 0 ? "Certaines offres n’ont pas pu être vérifiées." : "Tes offres ont été actualisées.";
        }
        catch (Exception ex) { MessageLabel.Text = $"Chargement impossible : {ex.Message}"; }
        finally { DefinirChargement(false); _chargement = false; }
    }

    private async void OnRefreshClicked(object sender, EventArgs e) => await ChargerOffresAsync();

    private void OnOfferSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectionOffre = e.CurrentSelection.FirstOrDefault() as OffreCarteItem;
        bool ok = _selectionOffre != null;
        PrixEntry.IsEnabled = ModifierButton.IsEnabled = RetirerButton.IsEnabled = ok;
        PrixEntry.Text = _selectionOffre?.Offre.Prix.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty;
        SelectionLabel.Text = _selectionOffre == null ? "Sélectionne une offre pour la modifier." : _selectionOffre.Carte.Carte.Libelle;
    }

    private async void OnCreateOfferClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync(nameof(CreateSaleOfferPage));

    private async void OnUpdateOfferClicked(object sender, EventArgs e)
    {
        if (_selectionOffre == null) return;
        string texte = (PrixEntry.Text ?? string.Empty).Trim().Replace(',', '.');
        if (!decimal.TryParse(texte, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal prix) || prix <= 0) { MessageLabel.Text = "Saisis un prix valide supérieur à zéro."; return; }
        try { DefinirChargement(true); await ServiceApi.Instance.ModifierOffreAsync(_selectionOffre.Offre.Identifiant, prix); MessageLabel.Text = "Le prix de l’offre a été mis à jour."; }
        catch (Exception ex) { MessageLabel.Text = $"Modification impossible : {ex.Message}"; }
        finally { DefinirChargement(false); }
        await ChargerOffresAsync();
    }

    private async void OnRemoveOfferClicked(object sender, EventArgs e)
    {
        if (_selectionOffre == null) return;
        bool confirmer = await DisplayAlert("Retirer l’offre", $"Retirer l’offre de {_selectionOffre.Carte.Carte.Libelle} ?", "Retirer", "Annuler");
        if (!confirmer) return;
        try { DefinirChargement(true); await ServiceApi.Instance.SupprimerOffreAsync(_selectionOffre.Offre.Identifiant); MessageLabel.Text = "L’offre a été retirée du marché."; }
        catch (Exception ex) { MessageLabel.Text = $"Suppression impossible : {ex.Message}"; }
        finally { DefinirChargement(false); }
        await ChargerOffresAsync();
    }
}
