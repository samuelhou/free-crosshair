using System;
using Windows.UI.Xaml;

namespace FreeCrosshair.GameBar
{
    public static class Program
    {
        // UWP's XAML application object requires an MTA at startup.
        [MTAThread]
        public static void Main(string[] args)
        {
            Diag.Write("Main enter");
            Application.Start(delegate(ApplicationInitializationCallbackParams p)
            {
                Diag.Write("Application.Start callback");
                new App();
            });
            Diag.Write("Main exit");
        }
    }
}
