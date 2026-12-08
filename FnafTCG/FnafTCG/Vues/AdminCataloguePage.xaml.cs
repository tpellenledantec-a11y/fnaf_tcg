using System.Collections.ObjectModel;
using System.Globalization;
using FnafTCG.Modeles;
using FnafTCG.Services;

namespace FnafTCG.Vues;

public partial class AdminCataloguePage : ContentPage
{
    private readonly ObservableCollection<Carte> _cartes = new();
    private Carte? _selection;
    private bool _chargement;

    public AdminCataloguePage()
    {
        InitializeComponent();
        CartesCollection.ItemsSource = _cartes;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Protection de la page elle-même : masquer le bouton ne suffit pas,
        // car une navigation directe vers la route reste possible.
        bool estAdministrateur = await ServiceApi.Instance.VerifierAccesAdminAsync();
        if (!estAdministrateur)
        {
            await DisplayAlert("Accès refusé", "Cette page est réservée aux administrateurs.", "OK");
            await Shell.Current.GoToAsync("..");
            return;
        }

        await ChargerCartesAsync();
    }

    private void DefinirChargement(bool actif)
    {
        Chargement.IsVisible = actif;
        Chargement.IsRunning = actif;
    }

    private async Task ChargerCartesAsync()
    {
        if (_chargement) return;
        _chargement = true;
        DefinirChargement(true);
        try
        {
            _cartes.Clear();
            var cartes = await ServiceApi.Instance.RecupererToutesLesCartesAdminAsync();
            foreach (var carte in cartes.OrderBy(c => c.Marque).ThenBy(c => c.Modele)) _cartes.Add(carte);
            NombreCartesLabel.Text = _cartes.Count == 1 ? "1 carte" : $"{_cartes.Count} cartes";
            MessageLabel.Text = "Catalogue administrateur actualisé.";
        }
        catch (Exception ex)
        {
            MessageLabel.Text = $"Chargement impossible : {ex.Message}";
        }
        finally { DefinirChargement(false); _chargement = false; }
    }

    private async void OnRefreshClicked(object sender, EventArgs e) => await ChargerCartesAsync();

    private void OnCardSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selection = e.CurrentSelection.FirstOrDefault() as Carte;
        if (_selection == null) return;
        MarqueEntry.Text = _selection.Marque;
        ModeleEntry.Text = _selection.Modele;
        VarianteEntry.Text = _selection.Variante;
        RareteEntry.Text = _selection.Rarete;
        AnneeEntry.Text = _selection.Annee.ToString(CultureInfo.InvariantCulture);
        CirculationEntry.Text = _selection.Circulation.ToString(CultureInfo.InvariantCulture);
        ImageEntry.Text = _selection.ImageUrl;
        PrixEntry.Text = _selection.Prix.ToString(CultureInfo.InvariantCulture);
        FormTitle.Text = "MODIFIER LA RÉFÉRENCE SÉLECTIONNÉE";
        EnregistrerButton.Text = "Enregistrer les modifications";
        MessageLabel.Text = $"Référence sélectionnée : {_selection.Libelle}.";
    }

    private DemandeAdminCarte LireFormulaire()
    {
        if (string.IsNullOrWhiteSpace(MarqueEntry.Text) || string.IsNullOrWhiteSpace(ModeleEntry.Text) ||
            string.IsNullOrWhiteSpace(VarianteEntry.Text) || string.IsNullOrWhiteSpace(RareteEntry.Text) ||
            string.IsNullOrWhiteSpace(ImageEntry.Text))
            throw new Exception("Complète la marque, le modèle, la variante, la rareté et l’image.");
        if (!int.TryParse(AnneeEntry.Text, out int annee) || annee <= 0) throw new Exception("L’année doit être valide.");
        if (!int.TryParse(CirculationEntry.Text, out int circulation) || circulation < 0) throw new Exception("La circulation doit être un entier positif ou nul.");
        string prixTexte = (PrixEntry.Text ?? "").Trim().Replace(',', '.');
        if (!decimal.TryParse(prixTexte, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal prix) || prix <= 0) throw new Exception("Le prix doit être supérieur à zéro.");
        if (!Uri.TryCreate(ImageEntry.Text.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)) throw new Exception("L’image doit être une URL HTTP ou HTTPS.");
        return new DemandeAdminCarte { Marque = MarqueEntry.Text.Trim(), Modele = ModeleEntry.Text.Trim(), Variante = VarianteEntry.Text.Trim(), Annee = annee, Rarete = RareteEntry.Text.Trim(), Circulation = circulation, ImageUrl = uri.ToString(), Prix = prix, Devise = "CRD" };
    }

    private async void OnSaveCardClicked(object sender, EventArgs e)
    {
        try
        {
            var demande = LireFormulaire();
            DefinirChargement(true);
            if (_selection == null)
            {
                await ServiceApi.Instance.CreerCarteAdminAsync(demande);
                MessageLabel.Text = "La carte a été créée dans le catalogue.";
            }
            else
            {
                await ServiceApi.Instance.ModifierCarteAdminAsync(_selection.Identifiant, demande);
                MessageLabel.Text = "La carte a été modifiée dans le catalogue.";
            }
            ReinitialiserFormulaire();
            await RechargerSansVerrouAsync();
        }
        catch (Exception ex) { MessageLabel.Text = $"Enregistrement impossible : {ex.Message}"; }
        finally { DefinirChargement(false); }
    }

    private async Task RechargerSansVerrouAsync()
    {
        _cartes.Clear();
        var cartes = await ServiceApi.Instance.RecupererToutesLesCartesAdminAsync();
        foreach (var carte in cartes.OrderBy(c => c.Marque).ThenBy(c => c.Modele)) _cartes.Add(carte);
        NombreCartesLabel.Text = _cartes.Count == 1 ? "1 carte" : $"{_cartes.Count} cartes";
    }

    private async void OnDeleteCardClicked(object sender, EventArgs e)
    {
        if (_selection == null) { MessageLabel.Text = "Sélectionne d’abord une carte."; return; }
        bool confirmer = await DisplayAlert("Supprimer la référence", $"Supprimer {_selection.Libelle} du catalogue ? Cette action est irréversible.", "Supprimer", "Annuler");
        if (!confirmer) return;
        try
        {
            DefinirChargement(true);
            await ServiceApi.Instance.SupprimerCarteAdminAsync(_selection.Identifiant);
            ReinitialiserFormulaire();
            await RechargerSansVerrouAsync();
            MessageLabel.Text = "La référence a été supprimée.";
        }
        catch (Exception ex) { MessageLabel.Text = $"Suppression impossible : {ex.Message}"; }
        finally { DefinirChargement(false); }
    }

    private void OnClearClicked(object sender, EventArgs e)
    {
        ReinitialiserFormulaire();
        MessageLabel.Text = "Formulaire réinitialisé.";
    }

    private void ReinitialiserFormulaire()
    {
        _selection = null;
        CartesCollection.SelectedItem = null;
        MarqueEntry.Text = ModeleEntry.Text = VarianteEntry.Text = RareteEntry.Text = AnneeEntry.Text = CirculationEntry.Text = ImageEntry.Text = PrixEntry.Text = string.Empty;
        FormTitle.Text = "CRÉER UNE RÉFÉRENCE";
        EnregistrerButton.Text = "Créer la carte";
    }
}
