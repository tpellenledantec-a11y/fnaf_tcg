using FnafTCG.VuesModeles;
using FnafTCG.Services;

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
        if (!_cartesChargees)
        {
            _cartesChargees = true;
            await _vueModele.ChargerCartesCommand.ExecuteAsync(null);
        }

        // Le panneau complet n'est affiché qu'après validation des droits par l'API.
        bool estAdministrateur = await ServiceApi.Instance.VerifierAccesAdminAsync();
        AdminPanel.IsVisible = estAdministrateur;
    }

    private async void OnCreateSaleClicked(object sender, EventArgs e)
        => await Shell.Current.GoToAsync(nameof(CreateSaleOfferPage));

    private async void OnManageSaleClicked(object sender, EventArgs e)
        => await Shell.Current.GoToAsync(nameof(ManageSaleOfferPage));

    private async void OnAutomaticOrdersClicked(object sender, EventArgs e)
        => await Shell.Current.GoToAsync(nameof(AutomaticOrdersPage));

    private async void OnAdminClicked(object sender, EventArgs e)
        => await Shell.Current.GoToAsync(nameof(AdminCataloguePage));
}
