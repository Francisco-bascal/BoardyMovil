namespace Boardy.MAUI
{
    /// <summary>
    /// Aplicación MAUI: crea la única ventana, que contiene MainPage (la WebView con los componentes Blazor).
    /// </summary>
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState) =>
            new(new MainPage()) { Title = "Boardy" };
    }
}
