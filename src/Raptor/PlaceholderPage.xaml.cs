using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
namespace Raptor;
public sealed partial class PlaceholderPage : Page
{
    public PlaceholderPage() { InitializeComponent(); }
    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        var tag = e.Parameter as string ?? "feature1";
        PageTitle.Text = tag switch { "feature1" => "Feature 1", "feature2" => "Feature 2", "feature3" => "Feature 3", "feature4" => "Feature 4", "settings" => "Settings", "about" => "About Raptor", _ => "Raptor" };
        Eyebrow.Text = tag == "settings" ? "PREFERENCES" : tag == "about" ? "THE PROJECT" : "WORKSPACE";
    }
}
