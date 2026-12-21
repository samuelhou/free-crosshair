using System;
using Microsoft.Gaming.XboxGameBar;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace FreeCrosshair.GameBar
{
    sealed partial class App : Application
    {
        private XboxGameBarWidget widget;

        public App()
        {
            Diag.Write("App ctor");
            Suspending += OnSuspending;
        }

        protected override void OnActivated(IActivatedEventArgs args)
        {
            try
            {
                Diag.Write("OnActivated kind=" + args.Kind);
                XboxGameBarWidgetActivatedEventArgs widgetArgs = null;
                if (args.Kind == ActivationKind.Protocol)
                {
                    IProtocolActivatedEventArgs protocolArgs = args as IProtocolActivatedEventArgs;
                    if (protocolArgs != null && protocolArgs.Uri.Scheme == "ms-gamebarwidget")
                        widgetArgs = args as XboxGameBarWidgetActivatedEventArgs;
                }
                Diag.Write("widgetArgs=" + (widgetArgs != null) + " launch=" + (widgetArgs != null ? widgetArgs.IsLaunchActivation.ToString() : "-"));

                if (widgetArgs == null) return;

                if (widgetArgs.IsLaunchActivation)
                {
                    Frame rootFrame = new Frame();
                    rootFrame.NavigationFailed += OnNavigationFailed;
                    Window.Current.Content = rootFrame;
                    Diag.Write("before new XboxGameBarWidget");

                    // Hold this object for the lifetime of the widget. Game Bar and the widget
                    // exchange activation and state through this channel.
                    widget = new XboxGameBarWidget(widgetArgs, Window.Current.CoreWindow, rootFrame);
                    Diag.Write("after new XboxGameBarWidget");
                    rootFrame.Content = new WidgetPage(widget);
                    Diag.Write("after WidgetPage");
                    Window.Current.Closed += WidgetWindow_Closed;
                    Window.Current.Activate();
                    Diag.Write("OnActivated done");
                }
                // Repeated activations (for example, a command delivered by URI) do not require
                // a new XboxGameBarWidget. This widget has no widget-to-widget commands yet.
            }
            catch (Exception ex)
            {
                Diag.Write("OnActivated ERROR " + ex);
                throw;
            }
        }

        private void WidgetWindow_Closed(object sender, Windows.UI.Core.CoreWindowEventArgs e)
        {
            widget = null;
            Window.Current.Closed -= WidgetWindow_Closed;
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            // A normal foreground launch is useful for developing the page outside Game Bar.
            Frame rootFrame = Window.Current.Content as Frame;
            if (rootFrame == null)
            {
                rootFrame = new Frame();
                rootFrame.NavigationFailed += OnNavigationFailed;
                Window.Current.Content = rootFrame;
            }
            if (!e.PrelaunchActivated)
            {
                if (rootFrame.Content == null) rootFrame.Content = new WidgetPage(null);
                Window.Current.Activate();
            }
        }

        private void OnNavigationFailed(object sender, NavigationFailedEventArgs e)
        {
            throw new Exception("Failed to load the widget page.");
        }

        private void OnSuspending(object sender, SuspendingEventArgs e)
        {
            SuspendingDeferral deferral = e.SuspendingOperation.GetDeferral();
            widget = null;
            deferral.Complete();
        }
    }
}
