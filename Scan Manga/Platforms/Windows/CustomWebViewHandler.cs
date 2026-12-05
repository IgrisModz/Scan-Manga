using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Scan_Manga.Controls;
using Scan_Manga.Helpers;

namespace Scan_Manga.Platforms.Windows;

public partial class CustomWebViewHandler : WebViewHandler
{
    CoreWebView2? core;
    ulong? currentNavigationId;

    protected override void ConnectHandler(WebView2 platformView)
    {
        base.ConnectHandler(platformView);
        platformView.CoreWebView2Initialized += OnInitialized;
        if (platformView.CoreWebView2 is not null)
        {
            Attach(platformView.CoreWebView2);
        }
    }

    protected override void DisconnectHandler(WebView2 platformView)
    {
        platformView.CoreWebView2Initialized -= OnInitialized;
        if (core is not null)
        {
            core.NavigationStarting -= OnNavigationStarting;
            core.DOMContentLoaded -= OnDomContentLoaded;
            core.NavigationCompleted -= OnNavigationCompleted;
            core.NewWindowRequested -= OnNewWindowRequested;
            core = null;
        }
        currentNavigationId = null;
        base.DisconnectHandler(platformView);
    }

    void OnInitialized(WebView2 sender, CoreWebView2InitializedEventArgs args)
    {
        if (sender.CoreWebView2 is not null)
        {
            Attach(sender.CoreWebView2);
        }
    }

    void Attach(CoreWebView2 webView)
    {
        if (core == webView)
        {
            return;
        }
        core = webView;
        core.NavigationStarting += OnNavigationStarting;
        core.DOMContentLoaded += OnDomContentLoaded;
        core.NavigationCompleted += OnNavigationCompleted;
        core.NewWindowRequested += OnNewWindowRequested;
    }

    void OnNavigationStarting(CoreWebView2 sender, CoreWebView2NavigationStartingEventArgs args)
    {
        if (args.Cancel)
        {
            return;
        }
        if (!WebNavigationHelper.IsCloudflareChallenge(args.Uri))
        {
            if (WebNavigationHelper.IsImageUrl(args.Uri))
            {
                args.Cancel = true;
                return;
            }
            if (!WebNavigationHelper.IsInternalDomain(args.Uri))
            {
                args.Cancel = true;
                if (WebNavigationHelper.CanOpenExternal(args.Uri, args.IsUserInitiated && !args.IsRedirected))
                {
                    _ = WebNavigationHelper.OpenExternalAsync(args.Uri);
                }
                return;
            }
        }
        currentNavigationId = args.NavigationId;
        if (VirtualView is CustomWebView view)
        {
            view.Progress = 0.1;
        }
    }

    void OnDomContentLoaded(CoreWebView2 sender, CoreWebView2DOMContentLoadedEventArgs args)
    {
        if (currentNavigationId == args.NavigationId && VirtualView is CustomWebView view)
        {
            view.Progress = 0.8;
        }
    }

    void OnNavigationCompleted(CoreWebView2 sender, CoreWebView2NavigationCompletedEventArgs args)
    {
        if (currentNavigationId != args.NavigationId || VirtualView is not CustomWebView view)
        {
            return;
        }
        currentNavigationId = null;
        view.Progress = 1;
        if (args.HttpStatusCode >= 400)
        {
            var error = WebErrorHelper.GetHttpErrorInfo(args.HttpStatusCode);
            view.RaiseError($"{error.Title} ({args.HttpStatusCode})", error.Message);
        }
        else if (!args.IsSuccess && args.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
        {
            view.RaiseError($"Erreur de chargement ({args.WebErrorStatus})", "Une erreur est survenue lors du chargement de la page.");
        }
    }

    void OnNewWindowRequested(CoreWebView2 sender, CoreWebView2NewWindowRequestedEventArgs args)
    {
        args.Handled = true;
        if (!args.IsUserInitiated || WebNavigationHelper.IsImageUrl(args.Uri))
        {
            return;
        }
        if (WebNavigationHelper.IsInternalDomain(args.Uri))
        {
            sender.Navigate(args.Uri);
        }
        else if (WebNavigationHelper.CanOpenExternal(args.Uri, args.IsUserInitiated))
        {
            _ = WebNavigationHelper.OpenExternalAsync(args.Uri);
        }
    }
}
