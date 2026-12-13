using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FnafTCG.Modeles;
using FnafTCG.Services;
using FnafTCG.Vues;
using System.Collections.ObjectModel;

namespace FnafTCG.VuesModeles;

public partial class CartesVueModele : ObservableObject
{
    #region Attributs

    private ServiceApi serviceApi = ServiceApi.Instance;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalCartes))]
    private ObservableCollection<CartePossedee> cartesPossedees
        = new ObservableCollection<CartePossedee>();

    [ObservableProperty]
    private CartePossedee? carteSelectionnee;

    [ObservableProperty]
    private string message = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstDisponible))]
    private bool estOccupe;

    [ObservableProperty]

    private int nbSecrete;

    [ObservableProperty]

    private int nbLegendaire;

    [ObservableProperty]
    private int nbEpic;

    [ObservableProperty]
    private int nbRare;

    [ObservableProperty]
    private int nbCommun;

    [ObservableProperty]
    private decimal valeurTotale;

    [ObservableProperty]
    private double variationPourcentage;

    [ObservableProperty]
    private ObservableCollection<Carte> catalogue = new();

    [ObservableProperty]
    private ObservableCollection<Carte> catalogueFiltree = new();

    private string rechercheCatalogue = "";
    private string rareteCatalogue = "Toutes";
    private bool? triPrixCroissant;
    private bool? triNomCroissant;

    public void TrierCatalogueParPrix(bool croissant)
    {
        triPrixCroissant = croissant;
        triNomCroissant = null;
        FiltrerCatalogue();
    }

    public void TrierCatalogueParNom(bool croissant)
    {
        triNomCroissant = croissant;
        triPrixCroissant = null;
        FiltrerCatalogue();
    }

    public void FiltrerCatalogue(string? recherche = null, string? rarete = null)
    {
        if (recherche != null) rechercheCatalogue = recherche.Trim();
        if (rarete != null) rareteCatalogue = rarete;

        IEnumerable<Carte> resultat = Catalogue;
        if (!string.IsNullOrWhiteSpace(rechercheCatalogue))
        {
            resultat = resultat.Where(c =>
                (c.Modele?.Contains(rechercheCatalogue, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Marque?.Contains(rechercheCatalogue, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.Variante?.Contains(rechercheCatalogue, StringComparison.OrdinalIgnoreCase) ?? false));
        }
        if (rareteCatalogue != "Toutes")
            resultat = resultat.Where(c => string.Equals(c.Rarete, rareteCatalogue, StringComparison.OrdinalIgnoreCase));

        if (triPrixCroissant == true)
            resultat = resultat.OrderBy(c => c.Quote?.Price ?? decimal.MaxValue);
        else if (triPrixCroissant == false)
            resultat = resultat.OrderByDescending(c => c.Quote?.Price ?? decimal.MinValue);
        else if (triNomCroissant == true)
            resultat = resultat.OrderBy(c => c.Modele);
        else if (triNomCroissant == false)
            resultat = resultat.OrderByDescending(c => c.Modele);

        CatalogueFiltree = new ObservableCollection<Carte>(resultat);
    }
    #endregion

    #region Proprietes

    public bool EstDisponible => !EstOccupe;
    public int TotalCartes => CartesPossedees.Count;
    #endregion

    #region Commandes

    [RelayCommand]
    private async Task ChargerCartesAsync()
    {
        if (EstOccupe)
            return;

        EstOccupe = true;
        Message = "";
        try
        {
            CarteSelectionnee = null;
            CartesPossedees =
                await serviceApi.RecupererCartesPossedeesAsync();
            NbSecrete = CompterSecrete();
            NbLegendaire = CompterLedandaire();
            NbEpic = CompterEpic();
            NbRare = CompterRare();
            NbCommun = CompterCommun();
            ValeurTotale = CartesPossedees.Sum(c => c.ValeurActuelle);
            if (CartesPossedees.Count == 0)
                Message = "Votre compte ne possède aucune carte.";
        }
        catch (Exception erreur)
        {
            Message = erreur.Message;
        }
        finally
        {
            EstOccupe = false;
        }
    }

    [RelayCommand]
    private async Task GererOffreAsync()
    {
        if (EstOccupe)
            return;
        if (CarteSelectionnee == null)
        {
            Message = "Sélectionnez une carte.";
            return;
        }

        EstOccupe = true;
        try
        {
            await Shell.Current.Navigation.PushAsync(
                new OffrePage(CarteSelectionnee));
        }
        catch (Exception erreur)
        {
            Message = erreur.Message;
        }
        finally
        {
            EstOccupe = false;
        }
    }

    public static Color CouleurRarete(string? rarete)
    {
        return rarete?.ToUpper() switch
        {
            "RARE" => Color.FromArgb("#3B82F6"),
            "ÉPIQUE" => Color.FromArgb("#9B59F6"),
            "LÉGENDAIRE" => Color.FromArgb("#FFD700"),
            "SECRET" => Color.FromArgb("#E879F9"),
            _ => Color.FromArgb("#8A8A93")
        };
    }

    private int CompterSecrete()
    {
        int total = 0;
        foreach (CartePossedee cartePossedee in CartesPossedees)
        {
            string? rarete = cartePossedee.Carte.Rarete?.ToUpper();
            if (rarete == "SECRET")
                total++;
        }
        return total;
    }

    private int CompterEpic()
    {
        int total = 0;
        string epiques = "Épique";
        foreach (CartePossedee cartePossedee in CartesPossedees)
        {
            string? rarete = cartePossedee.Carte.Rarete?.ToUpper();
            
            if (rarete == epiques.ToUpper())
                total++;
        }
        return total;
    }
    private int CompterLedandaire()
    {
        int total = 0;
        string legendaire = "Légendaire";
        foreach (CartePossedee cartePossedee in CartesPossedees)
        {
            string? rarete = cartePossedee.Carte.Rarete?.ToUpper();
            if (rarete == legendaire.ToUpper())
                total++;
        }
        return total;
    }
    private int CompterRare()
    {
        int total = 0;
        foreach (CartePossedee cartePossedee in CartesPossedees)
        {
            string? rarete = cartePossedee.Carte.Rarete?.ToUpper();
            if (rarete == "RARE")
                total++;
        }
        return total;
    }
    private int CompterCommun()
    {
        int total = 0;
        foreach (CartePossedee cartePossedee in CartesPossedees)
        {
            string? rarete = cartePossedee.Carte.Rarete?.ToUpper();
            if (rarete == "COMMUNE")
                total++;
        }
        return total;
    }
    public async Task ChargerCatalogueAsync()
    {
        if (EstOccupe)
            return;

        EstOccupe = true;
        Message = "";
        try
        {
            List<Carte> cartes = await serviceApi.ObtenirCartesAsync();
            Catalogue = new ObservableCollection<Carte>(cartes);
            FiltrerCatalogue();
            if (Catalogue.Count == 0)
                Message = "Aucune carte dans le catalogue.";
        }
        catch (Exception erreur)
        {
            Message = erreur.Message;
        }
        finally
        {
            EstOccupe = false;
        }
    }
    #endregion
}
