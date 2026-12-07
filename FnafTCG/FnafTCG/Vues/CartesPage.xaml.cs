using FnafTCG.VuesModeles;

namespace FnafTCG.Vues;

public partial class CartesPage : ContentPage
{
    #region Constructeurs

    public CartesPage()
    {
        InitializeComponent();
        BindingContext = new CartesVueModele();
    }

    #endregion

    private async void OnCreateSaleClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CreateSaleOfferPage));
    }

    private async void OnManageSaleClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(ManageSaleOfferPage));
    }

    private async void OnAutomaticOrdersClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(AutomaticOrdersPage));
    }
}