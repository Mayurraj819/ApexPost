using System.Diagnostics;
#if ANDROID
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;
#endif
namespace ApexPost.Branch;
public partial class ScannerPage : ContentPage
{
    public ScannerModel Model { get; }
    private bool visible;
    private bool starting;
#if ANDROID
    private CameraBarcodeReaderView? camera;
    private readonly Stopwatch clock = new();
    private int processing;
    private string lastValue = "";
    private DateTime lastAt;
#endif
    public ScannerPage()
    {
        Model = new(App.Service); InitializeComponent(); BindingContext = Model;
        Model.PropertyChanged += (_, e) =>
        {
#if ANDROID
            if(e.PropertyName==nameof(ScannerModel.TorchOn) && camera!=null) camera.IsTorchOn=Model.TorchOn;
#endif
        };
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing(); visible=true; await StartCamera();
    }
    private async void StartClicked(object? sender,EventArgs e)=>await StartCamera();
    private async Task StartCamera()
    {
        if(!visible || starting || Model.CameraEnabled) return;
        starting=true;
        try
        {
#if ANDROID
            var denial=await DevicePermissions.Request<Permissions.Camera>();
            if(denial!=null) { Model.Message=denial; Model.Status="Use manual tracking or enable camera."; return; }
            if(!visible) return;
            camera=new CameraBarcodeReaderView
            {
                IsDetecting=false,
                Options=new BarcodeReaderOptions { Formats=BarcodeFormats.OneDimensional | BarcodeFormats.TwoDimensional, AutoRotate=true, Multiple=false }
            };
            camera.BarcodesDetected+=Detected;
            CameraHost.Children.Add(camera);
            Model.CameraEnabled=true; Model.Status="Camera ready. Align a label.";
            clock.Restart(); camera.IsDetecting=true;
#else
            Model.Status="Live camera scanning is not available on Windows. Pick a barcode image or enter tracking manually.";
#endif
        }
        catch(Exception ex) { Debug.WriteLine(ex.GetType().Name); Model.Status="Camera unavailable. Use manual entry or Open settings."; StopCamera(); }
        finally { starting=false; }
    }
#if ANDROID
    private void Detected(object? sender,BarcodeDetectionEventArgs args)
    {
        var value=args.Results.FirstOrDefault()?.Value;
        if(string.IsNullOrWhiteSpace(value) || Interlocked.Exchange(ref processing,1)!=0) return;
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                if(!visible || camera==null) return;
                if(lastValue==value && DateTime.UtcNow-lastAt<TimeSpan.FromSeconds(2)) return;
                lastValue=value; lastAt=DateTime.UtcNow;
                camera.IsDetecting=false; Model.DecodeMs=clock.ElapsedMilliseconds; await Model.Accept(value,true);
                // Deliberate short pause gives the user time to move each label away.
                await Task.Delay(800);
            }
            catch { Model.Status="Scan could not be processed. Try again."; }
            finally
            {
                Interlocked.Exchange(ref processing,0);
                if(visible && camera!=null) { clock.Restart(); camera.IsDetecting=true; }
            }
        });
    }
#endif
    private void StopCamera()
    {
#if ANDROID
        if(camera!=null)
        {
            camera.IsDetecting=false; camera.IsTorchOn=false; camera.BarcodesDetected-=Detected;
            CameraHost.Children.Remove(camera); camera.Handler?.DisconnectHandler(); camera=null;
        }
#endif
        Model.CameraEnabled=false; Model.TorchOn=false;
    }
    protected override void OnDisappearing() { visible=false; StopCamera(); base.OnDisappearing(); }
}
