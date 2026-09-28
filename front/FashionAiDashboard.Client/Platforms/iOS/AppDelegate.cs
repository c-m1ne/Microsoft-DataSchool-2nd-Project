using Foundation;
using Microsoft.Identity.Client;
using UIKit;

namespace FashionAiDashboard.Client;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

	// MSAL: 브라우저/Authenticator에서 msauth.{번들ID}://auth 로 돌아왔을 때 로그인 결과를 MSAL에 넘긴다.
	public override bool OpenUrl(UIApplication application, NSUrl url, NSDictionary options)
	{
		if (AuthenticationContinuationHelper.IsBrokerResponse(null))
		{
			AuthenticationContinuationHelper.SetBrokerContinuationEventArgs(url);
			return true;
		}

		if (AuthenticationContinuationHelper.SetAuthenticationContinuationEventArgs(url))
			return true;

		return base.OpenUrl(application, url, options);
	}
}
