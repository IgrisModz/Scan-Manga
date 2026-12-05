#if IOS || MACCATALYST
using System.Diagnostics.CodeAnalysis;
using Foundation;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using Scan_Manga.Controls;
using Scan_Manga.Helpers;
using WebKit;

namespace Scan_Manga.Platforms.iOS;

[SuppressMessage("Design", "CA1001", Justification = "Le délégué WebKit est libéré lors de la déconnexion du handler.")]
public class CustomWebViewHandler : WebViewHandler
{
	IDisposable? progressObserver;
	CustomNavigationDelegate? navigationDelegate;

	protected override void ConnectHandler(WKWebView platformView)
	{
		base.ConnectHandler(platformView);
		navigationDelegate = new CustomNavigationDelegate(this);
		platformView.NavigationDelegate = navigationDelegate;
		progressObserver = platformView.AddObserver("estimatedProgress", NSKeyValueObservingOptions.New, _ =>
		{
			if (VirtualView is CustomWebView view)
			{
				view.Progress = platformView.EstimatedProgress;
			}
		});
	}

	protected override void DisconnectHandler(WKWebView platformView)
	{
		progressObserver?.Dispose();
		progressObserver = null;
		platformView.NavigationDelegate = null!;
		navigationDelegate?.Dispose();
		navigationDelegate = null;
		base.DisconnectHandler(platformView);
	}

	class CustomNavigationDelegate(CustomWebViewHandler handler) : MauiWebViewNavigationDelegate(handler)
	{
		public override void DecidePolicy(WKWebView webView, WKNavigationAction navigationAction, Action<WKNavigationActionPolicy> decisionHandler)
		{
			var url = navigationAction.Request.Url?.AbsoluteString;
			if (string.IsNullOrWhiteSpace(url))
			{
				decisionHandler(WKNavigationActionPolicy.Cancel);
				return;
			}

			if (navigationAction.TargetFrame is { MainFrame: false })
			{
				decisionHandler(WKNavigationActionPolicy.Allow);
				return;
			}

			if (!WebNavigationHelper.IsCloudflareChallenge(url))
			{
				if (WebNavigationHelper.IsImageUrl(url))
				{
					decisionHandler(WKNavigationActionPolicy.Cancel);
					return;
				}

				if (!WebNavigationHelper.IsInternalDomain(url))
				{
					decisionHandler(WKNavigationActionPolicy.Cancel);
					if (WebNavigationHelper.CanOpenExternal(url, navigationAction.NavigationType == WKNavigationType.LinkActivated))
					{
						_ = WebNavigationHelper.OpenExternalAsync(url);
					}
					return;
				}
			}

			base.DecidePolicy(webView, navigationAction, decisionHandler);
		}

		[Export("webView:decidePolicyForNavigationResponse:decisionHandler:")]
		public void DecidePolicy(WKWebView webView, WKNavigationResponse response, Action<WKNavigationResponsePolicy> decisionHandler)
		{
			if (response.IsForMainFrame && response.Response is NSHttpUrlResponse httpResponse && httpResponse.StatusCode >= 400 && handler.VirtualView is CustomWebView view)
			{
				int statusCode = (int)httpResponse.StatusCode;
				var error = WebErrorHelper.GetHttpErrorInfo(statusCode);
				view.RaiseError($"{error.Title} ({statusCode})", error.Message);
			}
			decisionHandler(WKNavigationResponsePolicy.Allow);
		}

		public override void DidFailProvisionalNavigation(WKWebView webView, WKNavigation navigation, NSError error)
		{
			HandleError(error);
			base.DidFailProvisionalNavigation(webView, navigation, error);
		}

		public override void DidFailNavigation(WKWebView webView, WKNavigation navigation, NSError error)
		{
			HandleError(error);
			base.DidFailNavigation(webView, navigation, error);
		}

		void HandleError(NSError error)
		{
			if (error.Domain == "NSURLErrorDomain" && error.Code == -999)
			{
				return;
			}

			if (handler.VirtualView is CustomWebView view)
			{
				var info = WebErrorHelper.GetErrorMessage((int)error.Code);
				view.RaiseError(info.Title, info.Message);
			}
		}
	}
}
#endif
