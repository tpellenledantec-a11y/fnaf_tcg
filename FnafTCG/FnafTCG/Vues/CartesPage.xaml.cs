
using FnafTCG.VuesModeles;

namespace FnafTCG.Vues;

public partial class CartesPage : ContentPage
{
    private readonly CartesVueModele _vueModele;
    private bool _cartesChargees;

    public CartesPage()
    {
        InitializeComponent();

        _vueModele = new CartesVueModele();
        BindingContext = _vueModele;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Charger les cartes automatiquement à la première ouverture
        if (!_cartesChargees)
        {
            _cartesChargees = true;
            await _vueModele.ChargerCartesCommand.ExecuteAsync(null);
        }
    }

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
