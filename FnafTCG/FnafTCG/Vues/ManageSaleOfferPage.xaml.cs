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
    private bool _charge;
    private OffreCarteItem? _selection;

    public ManageSaleOfferPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_charge) return;
        _charge = true; Chargement.IsVisible = Chargement.IsRunning = true;
        try
        {
            var copies = await ServiceApi.Instance.RecupererCartesPossedeesAsync();
            foreach (var copie in copies)
            {
                try
                {
                    var offre = await ServiceApi.Instance.RecupererOffreAsync(copie);
                    if (offre != null) _offres.Add(new OffreCarteItem { Carte = copie, Offre = offre });
                }
                catch { /* Une carte sans offre ne doit pas bloquer les autres. */ }
            }
            OffresCollection.ItemsSource = _offres;
            if (_offres.Count == 0) MessageLabel.Text = "Aucune offre active trouvée.";
        }
        catch (Exception ex) { MessageLabel.Text = ex.Message; }
        finally { Chargement.IsRunning = Chargement.IsVisible = false; }
    }

    private void OnOfferSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selection = e.CurrentSelection.FirstOrDefault() as OffreCarteItem;
        PrixEntry.Text = _selection?.Offre.Prix.ToString("0.00", CultureInfo.CurrentCulture) ?? "";
    }

    private async void OnUpdateOfferClicked(object sender, EventArgs e)
    {
        if (_selection == null) { MessageLabel.Text = "Sélectionne une offre."; return; }
        var texte = PrixEntry.Text?.Trim().Replace(',', '.') ?? "";
        if (!decimal.TryParse(texte, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var prix) || prix <= 0)
        { MessageLabel.Text = "Saisis un prix supérieur à zéro."; return; }
        Chargement.IsVisible = Chargement.IsRunning = true;
        try
        {
            var modifiee = await ServiceApi.Instance.ModifierOffreAsync(_selection.Offre.Identifiant, prix);
            if (modifiee != null) _selection.Offre = modifiee;
            OffresCollection.ItemsSource = null; OffresCollection.ItemsSource = _offres;
            MessageLabel.Text = "Offre mise à jour.";
        }
        catch (Exception ex) { MessageLabel.Text = ex.Message; }
        finally { Chargement.IsRunning = Chargement.IsVisible = false; }
    }

    private async void OnRemoveOfferClicked(object sender, EventArgs e)
    {
        if (_selection == null) { MessageLabel.Text = "Sélectionne une offre."; return; }
        bool confirmer = await DisplayAlert("Retirer l’offre", "Confirmer le retrait de cette offre ?", "Retirer", "Annuler");
        if (!confirmer) return;
        Chargement.IsVisible = Chargement.IsRunning = true;
        try
        {
            await ServiceApi.Instance.SupprimerOffreAsync(_selection.Offre.Identifiant);
            _offres.Remove(_selection); _selection = null; PrixEntry.Text = "";
            MessageLabel.Text = "Offre retirée du marché.";
        }
        catch (Exception ex) { MessageLabel.Text = ex.Message; }
        finally { Chargement.IsRunning = Chargement.IsVisible = false; }
    }
}
