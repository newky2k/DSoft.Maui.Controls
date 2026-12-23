using DSoft.Maui.Controls;

namespace MauiSampleApp;

public partial class FormFactorPage : ContentPage
{
    public FormFactorPage()
    {
        InitializeComponent();
        ShowCurrent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // CurrentChanged is static, so only listen while the page is showing.
        DSFormFactor.CurrentChanged += OnFormFactorChanged;
        ShowCurrent();
    }

    protected override void OnDisappearing()
    {
        DSFormFactor.CurrentChanged -= OnFormFactorChanged;
        base.OnDisappearing();
    }

    private void OnFormFactorChanged(object sender, FormFactorChangedEventArgs e)
    {
        ShowCurrent();
        LogLabel.Text = $"{DateTime.Now:HH:mm:ss.fff}  {e.FormFactor}, window {Window?.Width:0} x {Window?.Height:0}\n{LogLabel.Text}";
    }

    private void ShowCurrent() => CurrentLabel.Text = $"App: {DSFormFactor.Current}, this window: {this.GetFormFactor()}";

    private async void OnCloseClicked(object sender, EventArgs e) => await Navigation.PopModalAsync();
}
