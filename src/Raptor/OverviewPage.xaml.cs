using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace Raptor;

public sealed partial class OverviewPage : Page
{
    public OverviewPage() => InitializeComponent();

    private void StorageHunterCard_Click(object sender, RoutedEventArgs e)
    {
        Frame.Navigate(typeof(StorageHunterPage));
    }

    private void FeatureCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string tag })
            Frame.Navigate(typeof(PlaceholderPage), tag);
    }

    private void Card_PointerEntered(object sender, PointerRoutedEventArgs e) => AnimateCard(sender as FrameworkElement, 1.018, 0.94);
    private void Card_PointerExited(object sender, PointerRoutedEventArgs e) => AnimateCard(sender as FrameworkElement, 1.0, 1.0);

    private static void AnimateCard(FrameworkElement? element, double scale, double opacity)
    {
        if (element is null) return;
        if (element.RenderTransform is not ScaleTransform transform)
        {
            transform = new ScaleTransform { CenterX = element.ActualWidth / 2, CenterY = element.ActualHeight / 2 };
            element.RenderTransform = transform;
        }

        var storyboard = new Storyboard();
        var scaleX = new DoubleAnimation { To = scale, Duration = TimeSpan.FromMilliseconds(180), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        var scaleY = new DoubleAnimation { To = scale, Duration = TimeSpan.FromMilliseconds(180), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        var fade = new DoubleAnimation { To = opacity, Duration = TimeSpan.FromMilliseconds(180), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        Storyboard.SetTarget(scaleX, transform); Storyboard.SetTargetProperty(scaleX, "ScaleX");
        Storyboard.SetTarget(scaleY, transform); Storyboard.SetTargetProperty(scaleY, "ScaleY");
        Storyboard.SetTarget(fade, element); Storyboard.SetTargetProperty(fade, "Opacity");
        storyboard.Children.Add(scaleX); storyboard.Children.Add(scaleY); storyboard.Children.Add(fade);
        storyboard.Begin();
    }
}