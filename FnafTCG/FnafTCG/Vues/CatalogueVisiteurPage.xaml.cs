using FnafTCG.Modeles;
using FnafTCG.VuesModeles;

namespace FnafTCG.Vues;

public partial class CatalogueVisiteurPage : ContentPage
{
    public CatalogueVisiteurPage()
    {
        InitializeComponent();
        BindingContext = new CartesVueModele();
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        ((CartesVueModele)BindingContext).FiltrerCatalogue(recherche: e.NewTextValue);
    }

    private async void OnRarityFilterClicked(object sender, EventArgs e)
    {
        string? choix = await DisplayActionSheet("Filtrer par rareté", "Annuler", null,
            "Toutes", "Commune", "Rare", "Épique", "Légendaire", "Secret");
        if (string.IsNullOrWhiteSpace(choix) || choix == "Annuler") return;
        ((CartesVueModele)BindingContext).FiltrerCatalogue(rarete: choix);
        RarityFilterButton.Text = choix == "Toutes" ? "Toutes les raretés ▾" : choix + " ▾";
    }

    private async void OnPriceFilterClicked(object sender, EventArgs e)
    {
        string? choix = await DisplayActionSheet("Trier par prix", "Annuler", null,
            "Prix croissant", "Prix décroissant");
        if (choix == "Prix croissant")
        {
            ((CartesVueModele)BindingContext).TrierCatalogueParPrix(true);
            PriceFilterButton.Text = "Prix ↑";
        }
        else if (choix == "Prix décroissant")
        {
            ((CartesVueModele)BindingContext).TrierCatalogueParPrix(false);
            PriceFilterButton.Text = "Prix ↓";
        }
    }

    private async void OnSortFilterClicked(object sender, EventArgs e)
    {
        string? choix = await DisplayActionSheet("Trier le catalogue", "Annuler", null,
            "Nom A-Z", "Nom Z-A");
        if (choix == "Nom A-Z")
        {
            ((CartesVueModele)BindingContext).TrierCatalogueParNom(true);
            SortFilterButton.Text = "Nom A-Z";
        }
        else if (choix == "Nom Z-A")
        {
            ((CartesVueModele)BindingContext).TrierCatalogueParNom(false);
            SortFilterButton.Text = "Nom Z-A";
        }
    }

    private async void OnOpenCardDetailClicked(object sender, EventArgs e)
    {
        if (sender is Button bouton && bouton.BindingContext is Carte carte)
        {
            CartePossedee exemplaire = new CartePossedee { Carte = carte };
            await Shell.Current.Navigation.PushAsync(new CardDetailPage(exemplaire));
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        CartesVueModele vueModele = (CartesVueModele)BindingContext;
        await vueModele.ChargerCatalogueAsync();
    }
}
