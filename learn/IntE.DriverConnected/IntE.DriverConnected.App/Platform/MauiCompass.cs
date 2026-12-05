using MauiSensors = Microsoft.Maui.Devices.Sensors;

namespace IntE.DriverConnected.App.Platform;

/// <summary>
/// The core's compass port from MAUI's <see cref="MauiSensors.Compass"/> (section E.5). It needs
/// no permission. On Android MAUI computes the heading from the accelerometer and magnetometer,
/// and the low-pass filter smooths it.
/// </summary>
public sealed class MauiCompass : Core.Location.ICompass
{
    private readonly MauiSensors.ICompass _compass = MauiSensors.Compass.Default;

    public MauiCompass() =>
        _compass.ReadingChanged += (_, changed) => MainThread.BeginInvokeOnMainThread(
            () => HeadingChanged?.Invoke(this, changed.Reading.HeadingMagneticNorth));

    public bool IsSupported => _compass.IsSupported;

    public void Start()
    {
        if (!_compass.IsMonitoring)
        {
            // UI speed is plenty for an arrow; Fastest would cost battery for nothing.
            _compass.Start(MauiSensors.SensorSpeed.UI, applyLowPassFilter: true);
        }
    }

    public void Stop()
    {
        if (_compass.IsMonitoring)
        {
            _compass.Stop();
        }
    }

    public event EventHandler<double>? HeadingChanged;
}
