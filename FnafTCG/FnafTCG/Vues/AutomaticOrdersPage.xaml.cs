using System.Collections.ObjectModel;
using System.Globalization;
using FnafTCG.Modeles;
using FnafTCG.Services;

namespace FnafTCG.Vues;

public partial class AutomaticOrdersPage : ContentPage
{
    private readonly ObservableCollection<OrdreConditionnel> _ordres = new();
    private OrdreConditionnel? _selection;
    private bool _chargement;

    public AutomaticOrdersPage()
    {
        InitializeComponent();
        OrdresCollection.ItemsSource = _ordres;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ChargerOrdresAsync();
    }

    private async Task ChargerOrdresAsync()
    {
        if (_chargement) return;
        _chargement = true;
        DefinirChargement(true);
        _selection = null;
        SeuilEntry.Text = string.Empty;
        ModifierButton.IsEnabled = SupprimerButton.IsEnabled = false;
        _ordres.Clear();
        try
        {
            foreach (var ordre in await ServiceApi.Instance.RecupererOrdresConditionnelsAsync())
                _ordres.Add(ordre);
            NombreOrdresLabel.Text = _ordres.Count == 1 ? "1 ordre enregistré" : $"{_ordres.Count} ordres enregistrés";
            MessageLabel.Text = _ordres.Count == 0 ? "Aucun ordre conditionnel enregistré." : "Tes ordres sont synchronisés avec le serveur.";
        }
        catch (Exception ex)
        {
            MessageLabel.Text = $"Impossible de charger les ordres : {ex.Message}";
        }
        finally { _chargement = false; DefinirChargement(false); }
    }

    private void DefinirChargement(bool actif)
    {
        Chargement.IsVisible = actif;
        Chargement.IsRunning = actif;
        ActualiserButton.IsEnabled = !actif;
        CreerButton.IsEnabled = !actif;
        ModifierButton.IsEnabled = !actif && _selection != null;
        SupprimerButton.IsEnabled = !actif && _selection != null;
    }

    private void OnOrderSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selection = e.CurrentSelection.FirstOrDefault() as OrdreConditionnel;
        bool actif = _selection != null && !_chargement;
        ModifierButton.IsEnabled = SupprimerButton.IsEnabled = actif;
        SeuilEntry.IsEnabled = actif;
        SeuilEntry.Text = _selection?.Seuil.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty;
        SelectionLabel.Text = _selection == null ? "Sélectionne un ordre pour modifier son seuil." : _selection.Libelle;
    }

    private async void OnCreateOrderClicked(object sender, EventArgs e)
        => await Shell.Current.GoToAsync(nameof(CreateConditionalOrderPage));

    private async void OnRefreshClicked(object sender, EventArgs e)
        => await ChargerOrdresAsync();

    private async void OnUpdateOrderClicked(object sender, EventArgs e)
    {
        if (_selection == null) return;
        string texte = SeuilEntry.Text?.Trim().Replace(',', '.') ?? "";
        if (!decimal.TryParse(texte, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal seuil) || seuil <= 0)
        {
            MessageLabel.Text = "Saisis un seuil supérieur à zéro.";
            return;
        }
        var selection = _selection;
        DefinirChargement(true);
        try
        {
            await ServiceApi.Instance.ModifierOrdreConditionnelAsync(selection.Identifiant,
                new DemandeModificationOrdreConditionnel { Seuil = seuil, ExpireLe = selection.ExpireLe });
            selection.Seuil = seuil;
            int index = _ordres.IndexOf(selection);
            if (index >= 0) _ordres[index] = selection;
            _selection = selection;
            SeuilEntry.Text = seuil.ToString("0.00", CultureInfo.InvariantCulture);
            MessageLabel.Text = "L’ordre a été modifié sur le serveur.";
        }
        catch (Exception ex) { MessageLabel.Text = $"Modification impossible : {ex.Message}"; }
        finally { DefinirChargement(false); }
    }

    private async void OnDeleteOrderClicked(object sender, EventArgs e)
    {
        if (_selection == null) return;
        var selection = _selection;
        bool confirmer = await DisplayAlert("Supprimer l’ordre", "Cette suppression sera définitive.", "Supprimer", "Annuler");
        if (!confirmer) return;
        DefinirChargement(true);
        try
        {
            await ServiceApi.Instance.SupprimerOrdreConditionnelAsync(selection.Identifiant);
            _ordres.Remove(selection);
            _selection = null;
            OrdresCollection.SelectedItem = null;
            SeuilEntry.Text = string.Empty;
            SeuilEntry.IsEnabled = false;
            SelectionLabel.Text = "Sélectionne un ordre pour modifier son seuil.";
            NombreOrdresLabel.Text = _ordres.Count == 1 ? "1 ordre enregistré" : $"{_ordres.Count} ordres enregistrés";
            MessageLabel.Text = "L’ordre a été supprimé.";
        }
        catch (Exception ex) { MessageLabel.Text = $"Suppression impossible : {ex.Message}"; }
        finally { DefinirChargement(false); }
    }
}
