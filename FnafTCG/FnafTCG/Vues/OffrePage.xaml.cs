using FnafTCG.VuesModeles;
using FnafTCG.Modeles;

namespace FnafTCG.Vues;

public partial class OffrePage : ContentPage
{
    public OffrePage(CartePossedee cartePossedee)
    {
        InitializeComponent();
        BindingContext = new OffreVueModele(cartePossedee);
    }
}
