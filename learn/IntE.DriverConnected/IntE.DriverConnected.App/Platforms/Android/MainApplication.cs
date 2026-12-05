using Android.App;
using Android.Runtime;

namespace IntE.DriverConnected.App;

#if DEBUG
// Plain HTTP to 10.0.2.2 and nowhere else (Resources/xml/network_security_config.xml).
[Application(NetworkSecurityConfig = "@xml/network_security_config")]
#else
[Application]
#endif
public sealed class MainApplication(IntPtr handle, JniHandleOwnership ownership)
    : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
