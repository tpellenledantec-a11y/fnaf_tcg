using FnafTCG.VuesModeles;

namespace FnafTCG.Vues;

public partial class CatalogueMarchePage : ContentPage
{
    public CatalogueMarchePage()
    {
        InitializeComponent();
        BindingContext = new CartesVueModele();
    }
}
